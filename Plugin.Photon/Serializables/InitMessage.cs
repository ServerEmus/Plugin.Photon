using ServerShared.IO;
using System.Text;

namespace Plugin.Photon.Serializables;

public class InitMessage : ICustomSerializable
{
    public byte[] ProtocolVersion = [];
    public byte ClientSdkId;
    public byte[] ClientVersion = [];
    public bool IsIPv6;
    public string AppId = string.Empty;
    public void Deserialize(EndiannessReader reader)
    {
        reader.Endianness = Endianness.Big;
        byte ProtocolVersionMajor = reader.ReadByte();
        byte ProtocolVersionMinor = reader.ReadByte();
        ProtocolVersion = [ProtocolVersionMajor, ProtocolVersionMinor];
        ClientSdkId = (byte)(reader.ReadByte() >> 1);
        byte clientVersionMangled = reader.ReadByte(); // (byte)(clientVersion[0] << 4) | clientVersion[1]    -- IF IPv6 |= 128 -- OTHERWISE &= 127
        IsIPv6 = (clientVersionMangled & 0b10000000) != 0;
        byte clientVersion0 = (byte)((clientVersionMangled & 0b01110000) >> 4);
        byte clientVersion1 = (byte)(clientVersionMangled & 0b00001111);
        byte clientVersion2 = reader.ReadByte();
        byte clientVersion3 = reader.ReadByte();
        ClientVersion = [clientVersion0, clientVersion1, clientVersion2, clientVersion3];
        reader.ReadByte(); // Padding 0 byte.
        byte[] AppIdBytes = reader.ReadBytes(32);
        AppId = Encoding.UTF8.GetString(AppIdBytes);
    }

    public void Serialize(EndiannessWriter writer)
    {
        writer.Endianness = Endianness.Big;
        writer.Write(ProtocolVersion);
        writer.Write(ClientSdkId >> 1);

        byte mange = (byte)((byte)(ClientVersion[0] << 4) | ClientVersion[1]);
        if (IsIPv6)
        {
            mange |= 128;
        }
        else
        {
            mange &= 127;
        }

        writer.Write(mange);
        writer.Write(ClientVersion[2]);
        writer.Write(ClientVersion[3]);
        writer.Write((byte)0);
        writer.Write(Encoding.UTF8.GetBytes(AppId));
    }
}
