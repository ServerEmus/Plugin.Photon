using ServerShared.IO;

namespace Plugin.Photon.Serializables;

public class Header : IBigSerializable
{
    public bool IsServer => PeerId == 0;
    public short PeerId = -1;
    public byte CrcOrEncrypted;
    public byte CommandCount;
    public int ServerTime;
    public int Challenge;

    //public List<CommandPacket> Commands = [];

    public void Serialize(BinaryWriterBig writer)
    {
        writer.Write(PeerId);
        writer.Write(CrcOrEncrypted);
        writer.Write(CommandCount);
        writer.Write(ServerTime);
        writer.Write(Challenge);
    }

    public void Deserialize(BinaryReaderBig reader)
    {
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
}
