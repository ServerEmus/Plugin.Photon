using Plugin.Photon.Managers;
using Plugin.Photon.Protocols;
using Serilog;
using System.Text;

namespace Plugin.Photon.Datas;
public enum RtsMessageType : byte
{
    Init,
    InitResponse,
    Operation,
    OperationResponse,
    Event,
    DisconnectMessage,
    InternalOperationRequest,
    InternalOperationResponse,
    Message,
    RawMessage,
    Unknown = 255
}

public class MessageAndCallback : ICloneable
{
    public required ClientPeer peer;

    public RtsMessageType MessageType;
    public int Challenge;
    public bool IsNotValid;
    public OperationResponse? operationResponse;
    public OperationRequest? operationRequest;
    public EventData? eventData;
    public DisconnectMessage? disconnectMessage;
    public bool? IsInit;
    public bool IsEncrypted;


    public void Read(BinaryReader reader)
    {
        byte b = reader.ReadByte();
        IsNotValid = b != 243 && b != 253;
        if (IsNotValid)
        {
            Console.WriteLine("No regular operation UDP message");
            return;
        }

        byte b2 =  reader.ReadByte();
        byte b3 = (byte)(b2 & 127);
        MessageType = (RtsMessageType)b3;
        IsEncrypted = (b2 & 128) > 0;
        if (IsEncrypted)
        {
            if (!EncryptionManager.EncryptionByChallenge.TryGetValue(peer.Challenge, out var cryptoProvider))
            {
                Log.Error("This should not throw (Read IsEncrypted)!");
                return;
            }
            var data = cryptoProvider.Decrypt(reader.ReadBytes((int)(reader.BaseStream.Length - reader.BaseStream.Position)));
            reader = new(new MemoryStream(data));
        }
        switch (MessageType)
        {
            case RtsMessageType.Init:
                IsInit = true;
                byte ProtocolVersionMajor = reader.ReadByte();
                byte ProtocolVersionMinor = reader.ReadByte();
                byte ClientSdkId = (byte)(reader.ReadByte() >> 1);
                byte clientVersionMangled = reader.ReadByte(); // (byte)(clientVersion[0] << 4) | clientVersion[1]    -- IF IPv6 |= 128 -- OTHERWISE &= 127
                bool isIPv6 = (clientVersionMangled & 0b10000000) != 0;
                byte clientVersion0 = (byte)((clientVersionMangled & 0b01110000) >> 4);
                byte clientVersion1 = (byte)(clientVersionMangled & 0b00001111);
                byte clientVersion2 = reader.ReadByte();
                byte clientVersion3 = reader.ReadByte();
                byte zeroByte = reader.ReadByte();
                byte[] AppIdBytes = reader.ReadBytes(32);
                string AppId = Encoding.UTF8.GetString(AppIdBytes);
                peer.ClientVersion = [clientVersion0, clientVersion1, clientVersion2, clientVersion3];
                Log.Information("Message work initialized! Protocol: {ProtocolVersionMajor}{ProtocolVersionMinor} ClientSdkId: {ClientSdkId} {isIPv6} ClientVersion: {clientVersion} {zeroByte} AppId:{AppId}", ProtocolVersionMajor, ProtocolVersionMinor, ClientSdkId, isIPv6, peer.ClientVersion, zeroByte, AppId);
                peer.CoreProtocol = Protocol.GetProtocol([ProtocolVersionMajor, ProtocolVersionMinor]);
                break;
            case RtsMessageType.InitResponse:
                break;
            case RtsMessageType.Operation:
            case RtsMessageType.InternalOperationRequest:
                operationRequest = peer.CoreProtocol.DeserializeOperationRequest(reader);
                break;
            case RtsMessageType.OperationResponse:
            case RtsMessageType.InternalOperationResponse:
                operationResponse = peer.CoreProtocol.DeserializeOperationResponse(reader);
                break;
            case RtsMessageType.Event:
                eventData = peer.CoreProtocol.DeserializeEventData(reader);
                break;
            case RtsMessageType.DisconnectMessage:
                disconnectMessage = peer.CoreProtocol.DeserializeDisconnectMessage(reader);
                break;
            default:
                Console.WriteLine("unkown! " + MessageType);
                break;
        }
    }

    public void Write(BinaryWriter writer)
    {
        writer.Write((byte)243);
        var msg_type = (byte)MessageType;
        if (IsEncrypted)
        {
            msg_type |= 128;
            Log.Information("Sending IsEncrypted!");
        }
            
        writer.Write(msg_type);

        using MemoryStream ms = new();
        using BinaryWriter dataWriter = new(ms);

        if (operationResponse != null)
            peer.CoreProtocol.SerializeOperationResponse(dataWriter, operationResponse, false);
        if (operationRequest != null)
            peer.CoreProtocol.SerializeOperationRequest(dataWriter, operationRequest.OperationCode, operationRequest.Parameters, false);
        if (eventData != null)
            peer.CoreProtocol.SerializeEventData(dataWriter, eventData, false);
        if (disconnectMessage != null)
            peer.CoreProtocol.SerializeMessage(dataWriter, disconnectMessage);
        byte[] data = ms.ToArray();
        if (IsEncrypted)
        {
            if (peer == null)
            {
                Log.Error("Peer is null!! cannot encrypt packet!");
                return;
            }
            if (!EncryptionManager.EncryptionByChallenge.TryGetValue(peer.Challenge, out var cryptoProvider))
            {
                Log.Error("This should not throw! (EncryptionByChallenge)");
                return;
            }
            writer.Write(cryptoProvider.Encrypt(data));
        }
        else
            writer.Write(data);
    }

    public void Reset()
    {
        MessageType = RtsMessageType.Unknown;
        operationResponse = null;
        operationRequest = null;
        eventData = null;
        disconnectMessage = null;
        IsInit = null;
        IsEncrypted = false;
    }

    public override string ToString()
    {
        string? oprespone = operationResponse == null ? string.Empty : operationResponse.ToString();
        string? op_request = operationRequest == null ? string.Empty : operationRequest.ToString();
        return $"IsNotValid: {IsNotValid} {MessageType} {IsInit.HasValue} {IsEncrypted} {oprespone} {op_request}";
    }

    public object Clone()
    {
        return MemberwiseClone();
    }
}
