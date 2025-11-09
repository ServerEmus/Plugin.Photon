using Plugin.Photon.Datas;
using Plugin.Photon.Extensions;
using Plugin.Photon.PhotonRelated;
using Plugin.Photon.PhotonRelated.StructWrapping;
using System.Collections;
using System.Text;

namespace Plugin.Photon.Protocols;

public class Protocol16 : CoreProtocol
{
    public override string ProtocolType => "GpBinaryV16";
    public override byte[] VersionBytes => [1, 6];

    public override object? Deserialize(BinaryReader din, byte type, DeserializationFlags flags = DeserializationFlags.None)
    {
        bool LittleEndian = BitConverter.IsLittleEndian;
        GpType gpType = (GpType)type;
        return gpType switch
        {
            GpType.Unknown or GpType.Null => null,
            GpType.Dictionary => DeserializeDictionary(din),
            GpType.StringArray => DeserializeStringArray(din),
            GpType.Byte => DeserializeByte(din),
            GpType.Custom => DeserializeCustom(din, din.ReadByte()),
            GpType.Double => LittleEndian ? din.ReadDoubleBig() : din.ReadDouble(),
            GpType.EventData => DeserializeEventData(din, null, DeserializationFlags.None),
            GpType.Float => LittleEndian ? din.ReadDoubleBig() : din.ReadDouble(),
            GpType.Hashtable => DeserializeHashTable(din),
            GpType.Integer => din.ReadInt32Big(),
            GpType.Short => DeserializeShort(din),
            GpType.Long => LittleEndian ? din.ReadInt64Big() : din.ReadInt64(),
            GpType.IntegerArray => DeserializeIntArray(din),
            GpType.Boolean => din.ReadByte() > 0,
            GpType.OperationResponse => DeserializeOperationResponse(din, flags),
            GpType.OperationRequest => DeserializeOperationRequest(din, flags),
            GpType.String => DeserializeString(din),
            GpType.ByteArray => DeserializeByteArray(din),
            GpType.Array => DeserializeArray(din),
            GpType.ObjectArray => DeserializeObjectArray(din),
            _ => throw new Exception($"Deserialize(): {gpType}")
        };
    }

    public override byte DeserializeByte(BinaryReader din) => din.ReadByte();

    public override DisconnectMessage DeserializeDisconnectMessage(BinaryReader stream)
    {
        return new()
        {
            Code = DeserializeShort(stream),
            DebugMessage = Deserialize(stream, DeserializeByte(stream), DeserializationFlags.None) as string,
            Parameters = DeserializeParameterTable(stream)
        };
    }

    public override EventData DeserializeEventData(BinaryReader din, EventData? target = null, DeserializationFlags flags = DeserializationFlags.None)
    {
        EventData eventData = target ?? new();
        eventData.Code = DeserializeByte(din);
        DeserializeParameterTable(din, eventData.Parameters);
        return eventData;
    }

    public override OperationRequest DeserializeOperationRequest(BinaryReader din, DeserializationFlags flags = DeserializationFlags.None)
    {
        return new()
        {
            OperationCode = (Enums.OperationCode)DeserializeByte(din),
            Parameters = DeserializeParameterTable(din, null, flags)
        };
    }

    public override OperationResponse DeserializeOperationResponse(BinaryReader stream, DeserializationFlags flags = DeserializationFlags.None)
    {
        return new()
        {
            OperationCode = (Enums.OperationCode)DeserializeByte(stream),
            ReturnCode = DeserializeShort(stream),
            DebugMessage = Deserialize(stream, DeserializeByte(stream), DeserializationFlags.None) as string,
            Parameters = DeserializeParameterTable(stream)
        };
    }

    public override short DeserializeShort(BinaryReader din) => din.ReadInt16Big();

    public override void Serialize(BinaryWriter dout, object serObject, bool setType)
    {
        if (serObject == null)
        {
            if (!setType) return;
            dout.WriteByte(42);
        }
        else
        {
            Type type = serObject is StructWrapper structWrapper ? structWrapper.ttype : serObject.GetType();
            switch (GetCodeOfType(type))
            {
                case GpType.Dictionary:
                    SerializeDictionary(dout, (IDictionary)serObject, setType);
                    break;
                case GpType.Byte:
                    SerializeByte(dout, serObject.Get<byte>(), setType);
                    break;
                case GpType.Double:
                    SerializeDouble(dout, serObject.Get<double>(), setType);
                    break;
                case GpType.EventData:
                    SerializeEventData(dout, (EventData)serObject, setType);
                    break;
                case GpType.Float:
                    SerializeFloat(dout, serObject.Get<float>(), setType);
                    break;
                case GpType.Hashtable:
                    SerializeHashTable(dout, (Hashtable)serObject, setType);
                    break;
                case GpType.Integer:
                    SerializeInteger(dout, serObject.Get<int>(), setType);
                    break;
                case GpType.Short:
                    SerializeShort(dout, serObject.Get<short>(), setType);
                    break;
                case GpType.Long:
                    SerializeLong(dout, serObject.Get<long>(), setType);
                    break;
                case GpType.Boolean:
                    SerializeBoolean(dout, serObject.Get<bool>(), setType);
                    break;
                case GpType.OperationResponse:
                    SerializeOperationResponse(dout, (OperationResponse)serObject, setType);
                    break;
                case GpType.OperationRequest:
                    SerializeOperationRequest(dout, (OperationRequest)serObject, setType);
                    break;
                case GpType.String:
                    SerializeString(dout, (string)serObject, setType);
                    break;
                case GpType.ByteArray:
                    SerializeByteArray(dout, (byte[])serObject, setType);
                    break;
                case GpType.Array:
                    if (serObject is int[] intArray)
                    {
                        SerializeIntArrayOptimized(dout, intArray, setType);
                    }
                    else if (type.GetElementType() == typeof(object))
                    {
                        SerializeObjectArray(dout, (IList)(object[])serObject, setType);
                    }
                    else
                    {
                        SerializeArray(dout, (Array)serObject, setType);
                    }
                    break;
                case GpType.ObjectArray:
                    SerializeObjectArray(dout, (IList)serObject, setType);
                    break;
                default:
                    if (serObject is ArraySegment<byte> arraySegment)
                    {
                        SerializeByteArraySegment(dout, arraySegment.Array!, arraySegment.Offset, arraySegment.Count, setType);
                    }
                    else if (!SerializeCustom(dout, serObject))
                    {
                        throw new Exception($"cannot serialize(): {type}");
                    }
                    break;
            }
        }
    }

    public override void SerializeEventData(BinaryWriter stream, EventData serObject, bool setType)
    {
        if (setType) stream.WriteByte(101);
        stream.WriteByte(serObject.Code);
        SerializeParameterTable(stream, serObject.Parameters);
    }
    public void SerializeOperationRequest(BinaryWriter stream, OperationRequest operation, bool setType)
    {
        SerializeOperationRequest(stream, (byte)operation.OperationCode, operation.Parameters, setType);
    }

    public override void SerializeOperationRequest(BinaryWriter stream, byte operationCode, ParameterDictionary? parameters, bool setType)
    {
        if (setType) stream.WriteByte(113);
        stream.WriteByte(operationCode);
        SerializeParameterTable(stream, parameters);
    }

    public override void SerializeOperationResponse(BinaryWriter stream, OperationResponse serObject, bool setType)
    {
        if (setType) stream.WriteByte(112);
        stream.WriteByte((byte)serObject.OperationCode);
        SerializeShort(stream, serObject.ReturnCode, false);
        if (string.IsNullOrEmpty(serObject.DebugMessage))
            stream.WriteByte(42);
        else
            SerializeString(stream, serObject.DebugMessage, false);
        SerializeParameterTable(stream, serObject.Parameters);
    }

    public override void SerializeShort(BinaryWriter dout, short serObject, bool setType)
    {
        if (setType) dout.Write((byte)107);
        dout.WriteInt16Big(serObject);
    }

    public override void SerializeString(BinaryWriter dout, string serObject, bool setType)
    {
        if (setType) dout.WriteByte(115);
        int byteCount = Encoding.UTF8.GetByteCount(serObject);
        if (byteCount > short.MaxValue)
            throw new NotSupportedException($"Strings that exceed a UTF8-encoded byte-length of 32767 (short.MaxValue) are not supported. Yours is: {byteCount}");
        SerializeLengthAsShort(dout, byteCount, "String");
        dout.Write(Encoding.UTF8.GetBytes(serObject));
    }

    private static void SerializeByte(BinaryWriter dout, byte serObject, bool setType)
    {
        if (setType) dout.WriteByte(98);
        dout.WriteByte(serObject);
    }

    private static void SerializeBoolean(BinaryWriter dout, bool serObject, bool setType)
    {
        if (setType) dout.WriteByte(111);
        dout.WriteByte(serObject ? (byte)1 : (byte)0);
    }

    public static void SerializeLengthAsShort(BinaryWriter dout, int serObject, string type)
    {
        if (serObject > short.MaxValue || serObject < 0)
            throw new NotSupportedException($"Exceeding 32767 (short.MaxValue) entries are not supported. Failed writing {type}. Length: {serObject}");
        dout.WriteInt16Big((short)serObject);
    }


    private static void SerializeInteger(BinaryWriter dout, int serObject, bool setType)
    {
        if (setType) dout.WriteByte(105);
        dout.WriteInt32Big((int)serObject);
    }

    private static void SerializeLong(BinaryWriter dout, long serObject, bool setType)
    {
        if (setType) dout.WriteByte(108);
        if (!BitConverter.IsLittleEndian)
            dout.Write(serObject);
        else
            dout.WriteInt64Big(serObject);
    }

    private static void SerializeFloat(BinaryWriter dout, float serObject, bool setType)
    {
        if (setType) dout.WriteByte(102);
        if (!BitConverter.IsLittleEndian)
            dout.Write(serObject);
        else
            dout.WriteSingleBig(serObject);
    }

    private static void SerializeDouble(BinaryWriter dout, double serObject, bool setType)
    {
        if (setType) dout.WriteByte(100);
        if (!BitConverter.IsLittleEndian)
            dout.Write(serObject);
        else
            dout.WriteDoubleBig(serObject);
    }

    private void SerializeArray(BinaryWriter dout, Array serObject, bool setType)
    {
        if (setType) dout.WriteByte(121);
        SerializeLengthAsShort(dout, serObject.Length, "Array");
        Type? elementType = serObject.GetType().GetElementType();
        ArgumentNullException.ThrowIfNull(elementType);
        GpType codeOfType = GetCodeOfType(elementType);

        if (codeOfType != 0)
        {
            dout.WriteByte((byte)codeOfType);
            if (codeOfType == GpType.Dictionary)
            {
                SerializeDictionaryHeader(dout, serObject, out bool setKeyType, out bool setValueType);
                foreach (var item in serObject)
                {
                    SerializeDictionaryElements(dout, (IDictionary)item, setKeyType, setValueType);
                }
            }
            else
            {
                foreach (var item in serObject)
                {
                    Serialize(dout, item, false);
                }
            }
        }
        else
        {
            if (!Protocol.TypeDict.TryGetValue(elementType, out CustomType? customType))
                throw new NotSupportedException($"cannot serialize array of type {elementType}");

            dout.WriteByte(99);
            dout.WriteByte(customType.Code);
            foreach (var item in serObject)
            {
                if (customType.SerializeStreamFunction == null)
                {
                    byte[] buffer = customType.SerializeFunction!(item);
                    SerializeLengthAsShort(dout, buffer.Length, $"Custom Type {customType.Code}");
                    dout.Write(buffer, 0, buffer.Length);
                }
                else
                {
                    int position1 = (int)dout.BaseStream.Position;
                    dout.BaseStream.Position += 2;
                    short length = customType.SerializeStreamFunction(dout, item);
                    long position2 = dout.BaseStream.Position;
                    dout.BaseStream.Position = position1;
                    SerializeLengthAsShort(dout, length, $"Custom Type {customType.Code}");
                    dout.BaseStream.Position += length;

                    if (dout.BaseStream.Position != position2)
                        throw new Exception($"Serialization failed. Stream position corrupted. Should be {position2} is now: {dout.BaseStream.Position} serializedLength: {length}");
                }
            }
        }
    }

    private static void SerializeByteArray(BinaryWriter dout, byte[] serObject, bool setType)
    {
        if (setType) dout.WriteByte(120);
        SerializeInteger(dout, serObject.Length, false);
        dout.Write(serObject, 0, serObject.Length);
    }

    private static void SerializeByteArraySegment(BinaryWriter dout, byte[] serObject, int offset, int count, bool setType)
    {
        if (setType) dout.WriteByte(120);
        SerializeInteger(dout, count, false);
        dout.Write(serObject, offset, count);
    }

    private static void SerializeIntArrayOptimized(BinaryWriter dout, int[] serObject, bool setType)
    {
        if (setType) dout.WriteByte(121);
        SerializeLengthAsShort(dout, serObject.Length, "int[]");
        dout.WriteByte(105);
        byte[] buffer = new byte[serObject.Length * 4];
        for (int i = 0, j = 0; i < serObject.Length; i++, j += 4)
        {
            buffer[j] = (byte)(serObject[i] >> 24);
            buffer[j + 1] = (byte)(serObject[i] >> 16);
            buffer[j + 2] = (byte)(serObject[i] >> 8);
            buffer[j + 3] = (byte)serObject[i];
        }
        dout.Write(buffer, 0, buffer.Length);
    }

    private void SerializeStringArray(BinaryWriter dout, string[] serObject, bool setType)
    {
        if (setType) dout.WriteByte(97);
        SerializeLengthAsShort(dout, serObject.Length, "string[]");
        foreach (var str in serObject)
        {
            SerializeString(dout, str, false);
        }
    }

    private void SerializeObjectArray(BinaryWriter dout, IList objects, bool setType)
    {
        if (setType) dout.WriteByte(122);
        SerializeLengthAsShort(dout, objects.Count, "object[]");
        foreach (var obj in objects)
        {
            Serialize(dout, obj, true);
        }
    }

    private void SerializeHashTable(BinaryWriter dout, Hashtable serObject, bool setType)
    {
        if (setType) dout.WriteByte(104);
        SerializeLengthAsShort(dout, serObject.Count, "Hashtable");
        foreach (DictionaryEntry entry in serObject)
        {
            Serialize(dout, entry.Key, true);
            Serialize(dout, entry.Value!, true);
        }
    }

    private void SerializeDictionary(BinaryWriter dout, IDictionary serObject, bool setType)
    {
        if (setType) dout.WriteByte(68);
        SerializeDictionaryHeader(dout, serObject, out bool setKeyType, out bool setValueType);
        SerializeDictionaryElements(dout, serObject, setKeyType, setValueType);
    }

    private void SerializeDictionaryHeader(BinaryWriter writer, object dict, out bool setKeyType, out bool setValueType)
    {
        Type[] genericArguments = dict.GetType().GetGenericArguments();
        setKeyType = genericArguments[0] == typeof(object);
        setValueType = genericArguments[1] == typeof(object);

        writer.WriteByte(setKeyType ? (byte)0 : (byte)GetCodeOfType(genericArguments[0]));
        writer.WriteByte(setValueType ? (byte)0 : (byte)GetCodeOfType(genericArguments[1]));

        if (!setValueType && GetCodeOfType(genericArguments[1]) == GpType.Dictionary)
        {
            SerializeDictionaryHeader(writer, genericArguments[1]);
        }
    }

    private void SerializeDictionaryHeader(BinaryWriter writer, Type dictType)
    {
        SerializeDictionaryHeader(writer, (object)dictType, out bool _, out bool _);
    }

    private void SerializeDictionaryElements(BinaryWriter writer, IDictionary dictionary, bool setKeyType, bool setValueType)
    {
        SerializeLengthAsShort(writer, dictionary.Count, "Dictionary elements");
        foreach (DictionaryEntry entry in dictionary)
        {
            if (!setKeyType && entry.Key == null) throw new Exception("Can't serialize null in Dictionary with specific key-type.");
            if (!setValueType && entry.Value == null) throw new Exception("Can't serialize null in Dictionary with specific value-type.");
            Serialize(writer, entry.Key, setKeyType);
            Serialize(writer, entry.Value!, setValueType);
        }
    }

    private void SerializeParameterTable(BinaryWriter stream, ParameterDictionary? parameters)
    {
        if (parameters == null || parameters.Count == 0)
        {
            SerializeShort(stream, 0, false);
        }
        else
        {
            SerializeLengthAsShort(stream, parameters.Count, "ParameterTable");
            foreach (var parameter in parameters)
            {
                stream.WriteByte(parameter.Key);
                Serialize(stream, parameter.Value, true);
            }
        }
    }

    private static bool SerializeCustom(BinaryWriter dout, object serObject)
    {
        Type key = serObject is StructWrapper structWrapper ? structWrapper.ttype : serObject.GetType();
        if (!Protocol.TypeDict.TryGetValue(key, out CustomType? customType))
            return false;

        dout.WriteByte(99);
        dout.WriteByte(customType.Code);

        if (customType.SerializeFunction != null)
        {
            byte[] buffer = customType.SerializeFunction(serObject);
            SerializeLengthAsShort(dout, buffer.Length, $"Custom Type {customType.Code}");
            dout.Write(buffer, 0, buffer.Length);
            return true;
        }

        int position1 = (int)dout.BaseStream.Position;
        dout.BaseStream.Position += 2;
        short length = customType.SerializeStreamFunction!(dout, serObject);
        long position2 = dout.BaseStream.Position;
        dout.BaseStream.Position = position1;
        SerializeLengthAsShort(dout, length, $"Custom Type {customType.Code}");
        dout.BaseStream.Position += length;

        if (dout.BaseStream.Position != position2)
            throw new Exception($"Serialization failed. Stream position corrupted. Should be {position2} is now: {dout.BaseStream.Position} serializedLength: {length}");

        return true;
    }

    private string DeserializeString(BinaryReader din)
    {
        short length = DeserializeShort(din);
        if (length == 0) return string.Empty;
        if (length < 0) throw new NotSupportedException($"Received string type with unsupported length: {length}");
        return Encoding.UTF8.GetString(din.ReadBytes(length));
    }

    private static byte[] DeserializeByteArray(BinaryReader din, int size = -1)
    {
        if (size == -1) size = din.ReadInt32Big();
        return din.ReadBytes(size);
    }
    private ParameterDictionary DeserializeParameterTable(BinaryReader stream, ParameterDictionary? target = null, DeserializationFlags flag = DeserializationFlags.None)
    {
        short capacity = DeserializeShort(stream);
        ParameterDictionary dictionary = target ?? new(capacity);
        for (int i = 0; i < capacity; i++)
        {
            byte key = stream.ReadByte();
            object? obj = Deserialize(stream, stream.ReadByte(), flag);
            if (obj != null)
                dictionary[key] = obj;
        }
        return dictionary;
    }

    private static Type GetTypeOfCode(byte typeCode)
    {
        return typeCode switch
        {
            0 or 42 => typeof(object),
            68 => typeof(IDictionary),
            97 => typeof(string[]),
            98 => typeof(byte),
            99 => typeof(CustomType),
            100 => typeof(double),
            101 => typeof(EventData),
            102 => typeof(float),
            104 => typeof(Hashtable),
            105 => typeof(int),
            107 => typeof(short),
            108 => typeof(long),
            110 => typeof(int[]),
            111 => typeof(bool),
            112 => typeof(OperationResponse),
            113 => typeof(OperationRequest),
            115 => typeof(string),
            120 => typeof(byte[]),
            121 => typeof(Array),
            122 => typeof(object[]),
            _ => throw new Exception($"deserialize(): {typeCode}")
        };
    }

    private static GpType GetCodeOfType(Type type)
    {
        return Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => GpType.Boolean,
            TypeCode.Byte => GpType.Byte,
            TypeCode.Int16 => GpType.Short,
            TypeCode.Int32 => GpType.Integer,
            TypeCode.Int64 => GpType.Long,
            TypeCode.Single => GpType.Float,
            TypeCode.Double => GpType.Double,
            TypeCode.String => GpType.String,
            _ when type.IsArray => type == typeof(byte[]) ? GpType.ByteArray : GpType.Array,
            _ when type == typeof(Hashtable) => GpType.Hashtable,
            _ when type == typeof(List<object>) => GpType.ObjectArray,
            _ when type.IsGenericType && typeof(Dictionary<,>) == type.GetGenericTypeDefinition() => GpType.Dictionary,
            _ when type == typeof(EventData) => GpType.EventData,
            _ when type == typeof(OperationRequest) => GpType.OperationRequest,
            _ when type == typeof(OperationResponse) => GpType.OperationResponse,
            _ => GpType.Unknown,
        };
    }

    private static Array CreateArrayByType(byte arrayType, short length)
    {
        return Array.CreateInstance(GetTypeOfCode(arrayType), length);
    }

    private Array DeserializeArray(BinaryReader din)
    {
        short length = DeserializeShort(din);
        byte typeCode = din.ReadByte();

        return typeCode switch
        {
            68 => DeserializeDictionaryArray(din, length, out Array arrayResult) ? arrayResult : throw new Exception("Failed to deserialize dictionary array"),
            98 => DeserializeByteArray(din, length),
            99 => DeserializeCustomArray(din, length, din.ReadByte()),
            105 => DeserializeIntArray(din, length),
            120 => DeserializeByteArrayOfArrays(din, length),
            121 => DeserializeNestedArray(din, length),
            _ => DeserializeSimpleArray(din, typeCode, length)
        };
    }

    private UnknownType[] DeserializeCustomArray(BinaryReader reader, short length, byte typeCode)
    {
        long position = reader.BaseStream.Position;
        for (uint index = 0; index < length; ++index)
        {
            int num1 = DeserializeShort(reader);
            long available = reader.BaseStream.Length - reader.BaseStream.Position;
            int num2 = num1 > available ? (int)available : num1;
            reader.BaseStream.Position += num2;
        }
        return [new UnknownType { TypeCode = typeCode, Size = (int)(reader.BaseStream.Position - position) }];
    }

    private static Array DeserializeByteArrayOfArrays(BinaryReader din, short length)
    {
        Array array = Array.CreateInstance(typeof(byte[]), length);
        for (int i = 0; i < length; i++)
        {
            array.SetValue(DeserializeByteArray(din), i);
        }
        return array;
    }

    private Array DeserializeNestedArray(BinaryReader din, short length)
    {
        Array array = Array.CreateInstance(typeof(Array), length);
        for (int i = 0; i < length; i++)
        {
            array.SetValue(DeserializeArray(din), i);
        }
        return array;
    }

    private Array DeserializeSimpleArray(BinaryReader din, byte typeCode, short length)
    {
        Array array = CreateArrayByType(typeCode, length);
        for (int i = 0; i < length; i++)
        {
            array.SetValue(Deserialize(din, typeCode, DeserializationFlags.None), i);
        }
        return array;
    }

    private static int[] DeserializeIntArray(BinaryReader din, int size = -1)
    {
        if (size == -1) size = din.ReadInt32Big();
        int[] array = new int[size];
        for (int i = 0; i < size; i++)
        {
            array[i] = din.ReadInt32Big();
        }
        return array;
    }

    private string[] DeserializeStringArray(BinaryReader din)
    {
        int length = DeserializeShort(din);
        string[] array = new string[length];
        for (int i = 0; i < length; i++)
        {
            array[i] = DeserializeString(din);
        }
        return array;
    }

    private object?[] DeserializeObjectArray(BinaryReader din)
    {
        short length = DeserializeShort(din);
        object?[] array = new object[length];
        for (int i = 0; i < length; i++)
        {
            array[i] = Deserialize(din, din.ReadByte(), DeserializationFlags.None);
        }
        return array;
    }

    private Hashtable DeserializeHashTable(BinaryReader din)
    {
        int count = DeserializeShort(din);
        Hashtable hashtable = new(count);
        for (int i = 0; i < count; i++)
        {
            object? key = Deserialize(din, din.ReadByte(), DeserializationFlags.None);
            object? value = Deserialize(din, din.ReadByte(), DeserializationFlags.None);
            if (key == null)
                continue;
            if (key != null)
            {
                hashtable[key] = value;
            }
        }
        return hashtable;
    }

    private IDictionary? DeserializeDictionary(BinaryReader din)
    {
        byte keyTypeCode = din.ReadByte();
        byte valueTypeCode = din.ReadByte();
        if (keyTypeCode == 68 || keyTypeCode == 121)
            throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary keys.");
        if (valueTypeCode == 68 || valueTypeCode == 121)
            throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary values.");

        int count = DeserializeShort(din);
        bool dynamicKeyType = keyTypeCode == 0 || keyTypeCode == 42;
        bool dynamicValueType = valueTypeCode == 0 || valueTypeCode == 42;

        IDictionary? dictionary = (IDictionary?)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(GetTypeOfCode(keyTypeCode), GetTypeOfCode(valueTypeCode)));
        for (int i = 0; i < count; i++)
        {
            object? key = Deserialize(din, dynamicKeyType ? din.ReadByte() : keyTypeCode, DeserializationFlags.None);
            object? value = Deserialize(din, dynamicValueType ? din.ReadByte() : valueTypeCode, DeserializationFlags.None);
            if (key == null)
                continue;
            if (key != null)
            {
                dictionary?.Add(key, value);
            }
        }
        return dictionary;
    }

    private bool DeserializeDictionaryArray(BinaryReader din, short size, out Array arrayResult)
    {
        Type dictType = DeserializeDictionaryType(din, out byte keyTypeCode, out byte valueTypeCode);
        arrayResult = Array.CreateInstance(dictType, size);

        for (int i = 0; i < size; i++)
        {
            if (Activator.CreateInstance(dictType) is not IDictionary dictionary)
                return false;

            short count = DeserializeShort(din);
            for (int j = 0; j < count; j++)
            {
                object? key = keyTypeCode > 0 ? Deserialize(din, keyTypeCode, DeserializationFlags.None) : Deserialize(din, din.ReadByte(), DeserializationFlags.None);
                object? value = valueTypeCode > 0 ? Deserialize(din, valueTypeCode, DeserializationFlags.None) : Deserialize(din, din.ReadByte(), DeserializationFlags.None);
                if (key != null)
                {
                    dictionary.Add(key, value);
                }
            }
            arrayResult.SetValue(dictionary, i);
        }
        return true;
    }

    private static Type DeserializeDictionaryType(BinaryReader reader, out byte keyTypeCode, out byte valueTypeCode)
    {
        keyTypeCode = reader.ReadByte();
        valueTypeCode = reader.ReadByte();
        Type keyType = keyTypeCode switch
        {
            0 => typeof(object),
            68 or 121 => throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary keys."),
            _ => GetTypeOfCode(keyTypeCode)
        };
        Type valueType = valueTypeCode switch
        {
            0 => typeof(object),
            68 or 121 => throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary values."),
            _ => GetTypeOfCode(valueTypeCode)
        };
        return typeof(Dictionary<,>).MakeGenericType(keyType, valueType);
    }

    private byte[] DeserializeCustom(BinaryReader din, byte customTypeCode)
    {
        short length = DeserializeShort(din);
        if (length < 0)
            throw new InvalidDataException($"DeserializeCustom read negative length value: {length} customTypeCode: {customTypeCode}");

        byte[] buffer = new byte[length];
        din.Read(buffer, 0, length);
        return buffer;
    }

    public enum GpType : byte
    {
        Unknown = 0,
        Null = 42, // 0x2A
        Dictionary = 68, // 0x44
        StringArray = 97, // 0x61
        Byte = 98, // 0x62
        Custom = 99, // 0x63
        Double = 100, // 0x64
        EventData = 101, // 0x65
        Float = 102, // 0x66
        Hashtable = 104, // 0x68
        Integer = 105, // 0x69
        Short = 107, // 0x6B
        Long = 108, // 0x6C
        IntegerArray = 110, // 0x6E
        Boolean = 111, // 0x6F
        OperationResponse = 112, // 0x70
        OperationRequest = 113, // 0x71
        String = 115, // 0x73
        ByteArray = 120, // 0x78
        Array = 121, // 0x79
        ObjectArray = 122, // 0x7A
    }
}
