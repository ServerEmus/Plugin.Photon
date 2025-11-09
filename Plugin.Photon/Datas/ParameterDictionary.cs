using Plugin.Photon.PhotonRelated.StructWrapping;
using Serilog;
using System.Collections;
using System.Diagnostics;

namespace Plugin.Photon.Datas;

[DebuggerDisplay("Parameter count: {Count}")]
public class ParameterDictionary : IEnumerable<KeyValuePair<byte, object>>, IEnumerable
{
    public readonly Dictionary<byte, object> paramDict;

    public readonly StructWrapperPools wrapperPools = new();

    public object this[byte key]
    {
        get
        {
            object obj = paramDict[key];
            if (obj is not StructWrapper<object> result)
            {
                return obj;
            }

            return result;
        }
        set
        {
            paramDict[key] = value;
        }
    }

    public int Count => paramDict.Count;

    public ParameterDictionary()
    {
        paramDict = [];
    }

    public ParameterDictionary(int capacity)
    {
        paramDict = new(capacity);
    }

    public static implicit operator Dictionary<byte, object>(ParameterDictionary value)
    {
        return value.paramDict;
    }

    IEnumerator<KeyValuePair<byte, object>> IEnumerable<KeyValuePair<byte, object>>.GetEnumerator()
    {
        return ((IEnumerable<KeyValuePair<byte, object>>)paramDict).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<KeyValuePair<byte, object>>)paramDict).GetEnumerator();
    }

    public Dictionary<byte, object>.Enumerator GetEnumerator()
    {
        return paramDict.GetEnumerator();
    }

    public Dictionary<byte,object>.KeyCollection Keys => paramDict.Keys;

    public void Clear()
    {
        wrapperPools.Clear();
        paramDict.Clear();
    }

    public void Add(byte code, string value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Warning(code + " already exists as key in ParameterDictionary");
        }

        paramDict[code] = value;
    }

    public void Add(byte code, Hashtable value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Warning(code + " already exists as key in ParameterDictionary");
        }

        paramDict[code] = value;
    }

    public void Add(byte code, byte value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Error(code + " already exists as key in ParameterDictionary");
        }

        StructWrapper<byte> value2 = StructWrapperPools.mappedByteWrappers[value];
        paramDict[code] = value2;
    }

    public void Add(byte code, bool value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Error(code + " already exists as key in ParameterDictionary");
        }

        StructWrapper<bool> value2 = StructWrapperPools.mappedBoolWrappers[value ? 1 : 0];
        paramDict[code] = value2;
    }

    public void Add(byte code, short value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Warning(code + " already exists as key in ParameterDictionary");
        }

        paramDict[code] = value;
    }

    public void Add(byte code, int value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Warning(code + " already exists as key in ParameterDictionary");
        }

        paramDict[code] = value;
    }

    public void Add(byte code, long value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Warning(code + " already exists as key in ParameterDictionary");
        }

        paramDict[code] = value;
    }

    public void Add(byte code, object value)
    {
        if (paramDict.ContainsKey(code))
        {
            Log.Warning(code + " already exists as key in ParameterDictionary");
        }

        paramDict[code] = value;
    }

    public T Unwrap<T>(byte key)
    {
        object obj = paramDict[key];
        return obj.Unwrap<T>();
    }

    public T Get<T>(byte key)
    {
        object obj = paramDict[key];
        return obj.Get<T>();
    }

    public bool ContainsKey(byte key)
    {
        return paramDict.ContainsKey(key);
    }

    //
    // Summary:
    //     Will get the object using the key. If the key is invalid, will return null.
    //
    // Parameters:
    //   key:
    public object? TryGetObject(byte key)
    {
        if (paramDict.TryGetValue(key, out var val))
        {
            return val;
        }

        return null;
    }


    public T? TryGetObject<T>(byte key)
    {
        if (paramDict.TryGetValue(key, out var val))
        {
            return (T)val;
        }

        return default;
    }

    public bool TryGetValue(byte key, out object? value)
    {
        return paramDict.TryGetValue(key, out value);
    }

    public T TryGetValue<T>(byte key) where T : struct
    {
        if (TryGetValue(key, out T? out_t) && out_t.HasValue)
            return out_t.Value;
        return default;
    }

    public bool TryGetValue<T>(byte key, out T? value) where T : struct
    {
        bool flag = paramDict.TryGetValue(key, out object? val);
        if (!flag)
        {
            value = default(T);
            return false;
        }

        if (val is StructWrapper<T> structWrapper)
        {
            value = structWrapper.value;
        }
        else if (val is StructWrapper<object> structWrapper2)
        {
            value = (T?)structWrapper2.value;
        }
        else
        {
            value = (T?)val;
        }

        return flag;
    }
}
