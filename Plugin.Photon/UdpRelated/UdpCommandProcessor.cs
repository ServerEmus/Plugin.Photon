using Plugin.Photon.Diagnostics;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.Operations;
using Plugin.Photon.Protocols;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.IO;

namespace Plugin.Photon.UdpRelated;

internal static class UdpCommandProcessor
{
    public static void ProcessCommandPayload(ref PhotonUdpSession session, ref CommandPacket command)
    {
        if (command.Payload == null)
            return;

        byte[] payload = command.Payload;
        BinaryReaderBig reader = new(new MemoryStream(payload));
        BinaryReader normalReader = new(new MemoryStream(payload));
        Message message = new();
        message.Deserialize(reader);
        normalReader.BaseStream.Position = 2;

        if (message.IsEncrypted)
        {
            var data = EncryptionManager.TryDecrypt(session.Client.Challenge, payload[2..]);
            reader = new(new MemoryStream(data));
            normalReader = new(new MemoryStream(data));
        }

        if (PhotonPlugin.Cfg.Debugs.ShowMessage)
            Log.Debug("Processing Message: {Message}", message.Type);

        switch (message.Type)
        {
            case MessageType.Init:
                {
                    InitMessage init = new();
                    init.Deserialize(reader);
                    session.Client.CoreProtocol = Protocol.GetProtocol(init.ProtocolVersion);
                    session.Client.ClientVersion = init.ClientVersion;
                    session.Client.ClientSdkId = init.ClientSdkId;
                    session.Client.ClientAppId = init.AppId;
                    if (PhotonPlugin.Cfg.Debugs.ShowMessage)
                        Log.Debug("Client is now using {protocol} {version} {sdk} {appid}", session.Client.CoreProtocol.ProtocolType, init.ClientVersion, init.ClientSdkId, init.AppId);
                    if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceNetwork)
                        PhotonTrace.TracePacket("init", session.Client, $"protocol={session.Client.CoreProtocol.ProtocolType}; appId='{init.AppId}'; version={BitConverter.ToString(init.ClientVersion)}; sdk={init.ClientSdkId}");

                    UdpSender.SendMessage(session, ref command, new Message { Type = MessageType.InitResponse }, []);
                }
                return;
            case MessageType.InternalOperationRequest:
            case MessageType.OperationRequest:
                {
                    var request = session.Client.CoreProtocol.DeserializeOperationRequest(normalReader);
                    if (PhotonPlugin.Cfg.Debugs.ShowMessage)
                        Log.Debug("{PeerId:x2} OperationRequest: {request}", session.Client.PeerId, request);
                    if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceOperations)
                        PhotonTrace.TraceOperation("request", session.Client, request, null, $"commandType={command.Type}");

                    var processedResponse = OperationProcessor.ProcessCode(request.OperationCode, session.Client, request, command.Type);
                    if (processedResponse == null)
                    {
                        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceOperations)
                            PhotonTrace.TraceOperation("response-null", session.Client, request, null, null);
                        return;
                    }

                    using MemoryStream ms = new();
                    using BinaryWriter writer = new(ms);
                    session.Client.CoreProtocol.SerializeOperationResponse(writer, processedResponse, false);

                    UdpSender.SendMessage(session, ref command, new Message
                    {
                        Type = (message.Type == MessageType.OperationRequest) ? MessageType.OperationResponse : MessageType.InternalOperationResponse,
                        IsEncrypted = message.IsEncrypted,
                    }, ms.ToArray());

                    if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceOperations)
                        PhotonTrace.TraceOperation("response", session.Client, null, processedResponse, null);

                    if (session.Client.PostResponseActions.Count != 0)
                    {
                        foreach (var action in session.Client.PostResponseActions.ToArray())
                            action(session.Client);
                        session.Client.PostResponseActions.Clear();
                    }
                }
                break;
            case MessageType.Event:
                {
                    var eventData = session.Client.CoreProtocol.DeserializeEventData(normalReader);
                    if (PhotonPlugin.Cfg.Debugs.ShowMessage)
                        Log.Debug("{PeerId:x2} Event: {eventData}", session.Client.PeerId, eventData);
                    if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceEvents)
                        PhotonTrace.TraceEvent("received", session.Client, eventData);
                }
                return;
            case MessageType.DisconnectMessage:
                {
                    var disconnectMessage = session.Client.CoreProtocol.DeserializeDisconnectMessage(normalReader);
                    if (PhotonPlugin.Cfg.Debugs.ShowMessage)
                        Log.Debug("{PeerId:x2} disconnected: {disconnectMessage}", session.Client.PeerId, disconnectMessage);
                    EncryptionManager.EncryptionByChallenge.Remove(session.Client.Challenge);
                }
                return;
            case MessageType.Message:
            case MessageType.RawMessage:
            case MessageType.Unknown:
                Log.Information("Not implemented!");
                return;
            case MessageType.OperationResponse:
            case MessageType.InternalOperationResponse:
                {
                    var response = session.Client.CoreProtocol.DeserializeOperationResponse(normalReader);
                    if (PhotonPlugin.Cfg.Debugs.ShowMessage)
                        Log.Debug("{PeerId} OperationResponse: {response}", session.Client.PeerId, response);
                }
                return;
            default:
                return;
        }
    }
}
