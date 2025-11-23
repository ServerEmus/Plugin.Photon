using Plugin.Photon.Enums;
using Serilog;
using ServerShared.IO;
using System.Security.Cryptography;

namespace Plugin.Photon.Serializables;

internal class CommandPacket : ICustomSerializable
{
    public byte Flags;
    public CommandType Type;
    public byte ChannelID;
    public int ReliableSequenceNumber;
    public int UnreliableSequenceNumber;
    public int UnsequencedGroupNumber;
    public byte ReservedByte = 4;
    public int StartSequenceNumber;
    public int FragmentCount;
    public int FragmentNumber;
    public int TotalLength;
    public int FragmentOffset;
    public int AckReceivedReliableSequenceNumber;
    public int AckReceivedSentTime;
    public int Size;
    public byte[]? Payload;
    public short? peerID;

    public static readonly byte[] ConnectPacket = [0x04, 0xB0, 0x00, 0x00, 0x80, 0x00, 0x00, 0x00, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x13, 0x88, 0x00, 0x00, 0x00, 0x02, 0x00, 0x00, 0x00, 0x02];
    protected internal bool IsFlaggedUnsequenced => (Flags & (byte)CommandFlag.UNRELIABLE_UNSEQUENCED) > 0;
    protected internal bool IsFlaggedReliable => (Flags & (byte)CommandFlag.RELIABLE) > 0;
    public void Deserialize(EndiannessReader reader)
    {
        reader.Endianness = Endianness.Big;
        Type = (CommandType)reader.ReadByte();
        ChannelID = reader.ReadByte();
        Flags = reader.ReadByte();
        ReservedByte = reader.ReadByte();
        Size = reader.ReadInt32();
        ReliableSequenceNumber = reader.ReadInt32();
        int ShouldSetPayload = 0;
        switch (Type)
        {
            case CommandType.Ack:
            case CommandType.AckUnsequenced:
                AckReceivedReliableSequenceNumber = reader.ReadInt32();
                AckReceivedSentTime = reader.ReadInt32();
                break;
            case CommandType.VerifyConnect:
                peerID = reader.ReadInt16();
                byte[] connectPacket = reader.ReadBytes((int)(reader.BaseStream.Length - reader.BaseStream.Position));
                if (!connectPacket.SequenceEqual(ConnectPacket))
                {
                    Log.Warning("Connect package is not same as our connect package");
                }
                break;
            case CommandType.Unreliable:
                UnreliableSequenceNumber = reader.ReadInt32();
                ShouldSetPayload = Size - 16;
                break;
            case CommandType.Fragment:
            case CommandType.FragmentUnsequenced:
                StartSequenceNumber = reader.ReadInt32();
                FragmentCount = reader.ReadInt32();
                FragmentNumber = reader.ReadInt32();
                TotalLength = reader.ReadInt32();
                FragmentOffset = reader.ReadInt32();
                ShouldSetPayload = Size - 32;
                break;
            case CommandType.UnreliableUnsequenced:
                UnsequencedGroupNumber = reader.ReadInt32();
                ShouldSetPayload = Size - 16;
                break;
            default:
                ShouldSetPayload = Size - 12;
                break;
        }
        if (ShouldSetPayload != 0)
        {
            Payload = reader.ReadBytes(ShouldSetPayload);
            if (Type == CommandType.Connect)
                Payload = null;
        }
    }

    public void Serialize(EndiannessWriter writer)
    {
        writer.Endianness = Endianness.Big;
        short peerid = peerID ?? (short)RandomNumberGenerator.GetInt32(short.MaxValue);
        writer.Write((byte)Type);
        writer.Write(ChannelID);
        writer.Write(Flags);
        writer.Write(ReservedByte);
        writer.Write(Size);
        writer.Write(ReliableSequenceNumber);
        switch (Type)
        {
            case CommandType.Unreliable:
                writer.Write(UnreliableSequenceNumber);
                break;
            case CommandType.UnreliableUnsequenced:
                writer.Write(UnsequencedGroupNumber);
                break;
            case CommandType.Fragment:
            case CommandType.FragmentUnsequenced:
                writer.Write(StartSequenceNumber);
                writer.Write(FragmentCount);
                writer.Write(FragmentNumber);
                writer.Write(TotalLength);
                writer.Write(FragmentOffset);
                break;
            case CommandType.Ack:
            case CommandType.AckUnsequenced:
                writer.Write(AckReceivedReliableSequenceNumber);
                writer.Write(AckReceivedSentTime);
                break;
            case CommandType.Connect:
                writer.Write(peerid);
                writer.Write(ConnectPacket);
                break;
            case CommandType.VerifyConnect:
                writer.Write(peerid);
                writer.Write(ConnectPacket);
                break;
            default:
                break;
        }

        if (Payload != null)
            writer.Write(Payload);
    }

    public override string ToString()
    {
        string payload_size = Payload == null ? string.Empty : Payload.Length.ToString();
        return string.Format("Flags: {0}, Type: {1}, ChannelID: {2}, RSN: {3}, USN: {4}, UGN: {5}, RB: {6}, SQN: {7}, FC: {8}, FN: {9}, TL: {10}, FO: {11}, ackRSN: {12}, ackST: {13}, Size: {14}, payloadSize: {15}", new object[]
                    {
                Flags, Type, ChannelID, ReliableSequenceNumber, UnreliableSequenceNumber, UnsequencedGroupNumber, ReservedByte, StartSequenceNumber, FragmentCount, FragmentNumber,
                TotalLength, FragmentOffset,  AckReceivedReliableSequenceNumber, AckReceivedSentTime, Size, payload_size
                    });
    }
}
