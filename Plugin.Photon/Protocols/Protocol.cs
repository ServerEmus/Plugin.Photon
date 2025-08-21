using Plugin.Photon.PhotonRelated;

namespace Plugin.Photon.Protocols;

public static class Protocol
{
    internal static readonly Dictionary<Type, CustomType> TypeDict = [];
    internal static readonly Dictionary<byte, CustomType> CodeDict = [];
    internal static CoreProtocol ProtocolDefault = new Protocol18();

    internal static Protocol18 Protocol18 = new();
    internal static Protocol16 Protocol16 = new();

    public static bool TryRegisterType(Type type, byte typeCode, SerializeMethod serializeFunction, DeserializeMethod deserializeFunction)
    {
        if (CodeDict.ContainsKey(typeCode) || TypeDict.ContainsKey(type))
            return false;
        var customType = new CustomType(type, typeCode, serializeFunction, deserializeFunction);
        CodeDict[typeCode] = customType;
        TypeDict[type] = customType;
        return true;
    }

    public static bool TryRegisterType(Type type, byte typeCode, SerializeStreamMethod serializeFunction, DeserializeStreamMethod deserializeFunction)
    {
        if (CodeDict.ContainsKey(typeCode) || TypeDict.ContainsKey(type))
            return false;
        var customType = new CustomType(type, typeCode, serializeFunction, deserializeFunction);
        CodeDict[typeCode] = customType;
        TypeDict[type] = customType;
        return true;
    }

    public static CoreProtocol GetProtocol(byte[] versionBytes)
    {
        if (Protocol18.VersionBytes.SequenceEqual(versionBytes))
            return Protocol18;
        if (Protocol16.VersionBytes.SequenceEqual(versionBytes))
            return Protocol16;
        return ProtocolDefault;
    }

    public static void Serialize(short value, byte[] target, ref int targetOffset)
    {
        target[targetOffset++] = (byte)((uint)value >> 8);
        target[targetOffset++] = (byte)value;
    }

    public static void Serialize(int value, byte[] target, ref int targetOffset)
    {
        target[targetOffset++] = (byte)(value >> 24);
        target[targetOffset++] = (byte)(value >> 16);
        target[targetOffset++] = (byte)(value >> 8);
        target[targetOffset++] = (byte)value;
    }

    public static void Deserialize(out int value, byte[] source, ref int offset)
    {
        value = (source[offset++] << 24) | (source[offset++] << 16) | (source[offset++] << 8) | source[offset++];
    }

    public static void Deserialize(out short value, byte[] source, ref int offset)
    {
        value = (short)((source[offset++] << 8) | source[offset++]);
    }
}
