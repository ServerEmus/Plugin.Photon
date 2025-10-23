using System.Collections;

namespace Plugin.Photon.Extensions;

public static class HashtableExtension
{
    private static readonly List<object> keysWithNullValue = [];
    public static void Merge(this Hashtable target, Hashtable addHash)
    {
        if (addHash == null || target.Equals(addHash))
        {
            return;
        }

        foreach (object key in addHash.Keys)
        {
            target[key] = addHash[key];
        }
    }

    public static void StripKeysWithNullValues(this Hashtable original)
    {
        lock (keysWithNullValue)
        {
            keysWithNullValue.Clear();

            foreach (var key in original.Keys)
            {
                if (original[key] == null)
                {
                    keysWithNullValue.Add(key);
                }
            }

            for (int i = 0; i < keysWithNullValue.Count; i++)
            {
                var key = keysWithNullValue[i];
                original.Remove(key);
            }
        }
    }
}
