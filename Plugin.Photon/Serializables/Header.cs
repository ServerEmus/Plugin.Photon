using ServerShared.IO;

namespace Plugin.Photon.Serializables;

public class Header : ICustomSerializable
{
    public static int Size => sizeof(short) + sizeof(byte) + sizeof(byte) + sizeof(int) + sizeof(int);

    public bool IsServer => PeerId == 0;
    public short PeerId = -1;
    public byte CrcOrEncrypted;
    public byte CommandCount;
    public int ServerTime;
    public int Challenge;

    public void Serialize(EndiannessWriter writer)
    {
        writer.Endianness = Endianness.Big;
        writer.Write(PeerId);
        writer.Write(CrcOrEncrypted);
        writer.Write(CommandCount);
        writer.Write(ServerTime);
        writer.Write(Challenge);
    }

    public void Deserialize(EndiannessReader reader)
    {
        reader.Endianness = Endianness.Big;
        PeerId = reader.ReadInt16();
        CrcOrEncrypted = reader.ReadByte();
        CommandCount = reader.ReadByte();
        ServerTime = reader.ReadInt32();
        Challenge = reader.ReadInt32();
    }

    public void Reset()
    {
        PeerId = -1;
        CrcOrEncrypted = 0;
        CommandCount = 0;
        ServerTime = 0;
        Challenge = 0;
    }

    public override string ToString()
    {
        return 
            $"Is Server: {IsServer}" +
            $" PeerId: {PeerId:x2}" +
            $" CrcOrEncrypted: {CrcOrEncrypted}" +
            $" CommandCount: {CommandCount}" +
            $" ServerTime: {ServerTime:x2}" +
            $" Challenge: {Challenge:x2}";
    }
}
