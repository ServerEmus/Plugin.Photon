using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.Protocols;
using Plugin.Photon.Serializables;
using Serilog;
using ServerShared.IO;

namespace Plugin.Photon.UdpRelated;

internal static class UdpPayloadProcessor
{
    public static void ProcessCommandPayload(ref UdpSession session, CommandPacket command, ref Header oldHeader)
    {
        if (command.Payload == null)
            return;
        BinaryReaderBig reader = new(new MemoryStream(command.Payload!));
        Message message = new();
        message.Deserialize(reader);

        if (message.IsEncrypted)
        {
            if (!EncryptionManager.EncryptionByChallenge.TryGetValue(session.Client.Challenge, out var cryptoProvider))
            {
                Log.Error("This should not throw (Read IsEncrypted)!");
                return;
            }
            var data = cryptoProvider.Decrypt(reader.ReadBytes((int)(reader.BaseStream.Length - reader.BaseStream.Position)));
            reader = new(new MemoryStream(data));
        }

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

                    // Send response.
                }
                return;
            case MessageType.InternalOperationRequest:
            case MessageType.OperationRequest:
                // TODO: process event.
                break;
            case MessageType.Event:
                // TODO: process event.
                return;
            case MessageType.DisconnectMessage:
                var disconnectMessage = session.Client.CoreProtocol.DeserializeDisconnectMessage(reader);
                Log.Information("{PeerId} disconnected: {disconnectMessage}", session.Client.PeerId, disconnectMessage);
                return;
            case MessageType.Message:
            case MessageType.RawMessage:
            case MessageType.Unknown:
                Log.Information("Not implemented!");
                return;
            case MessageType.OperationResponse:
            case MessageType.InternalOperationResponse:
                Log.Information("These are client only (Do not process these)!");
                return;
            default:
                return;
        }

    }
}
