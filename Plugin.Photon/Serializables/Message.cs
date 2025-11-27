using Plugin.Photon.Enums;
using Serilog;
using ServerShared.IO;

namespace Plugin.Photon.Serializables;

public class Message : ICustomSerializable
{
    public const byte OldMagicValue = 253;
    public const byte NewMagicValue = 243;
    public bool IsValid;
    public MessageType Type;
    public bool IsEncrypted;
    public void Deserialize(EndiannessReader reader)
    {
        reader.Endianness = Endianness.Big;
        if (reader.BaseStream.Length < 2)
        {
            Log.Warning("Discard this message, not valid!");
            return;
        }
        byte magicByte = reader.ReadByte();
        if (magicByte != NewMagicValue && magicByte != OldMagicValue)
        {
            Log.Warning("Discard this message, magic byte unknown! {MagicByte}", magicByte);
            return;
        }

        byte messageByte = reader.ReadByte();
        byte msgType = (byte)(messageByte & 127);
        Type = (MessageType)msgType;
        IsEncrypted = (messageByte & 128) > 0;
    }

    public void Serialize(EndiannessWriter writer)
    {
        writer.Endianness = Endianness.Big;
        writer.Write(NewMagicValue);
        byte msg_type = (byte)Type;
        if (IsEncrypted)
        {
            Log.Warning("Sending encrypted message, are you sure this is intended?");
            msg_type |= 128;
        }

        writer.Write(msg_type);
    }
}
