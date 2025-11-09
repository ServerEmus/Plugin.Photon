namespace Plugin.Photon.Datas;

public class EventData
{
    public byte Code;
    public ParameterDictionary Parameters = [];
    public const byte SenderKey = 254;
    public int sender = -1;
    public const byte CustomDataKey = 245;
    public object? customData;
    public int Sender
    {
        get
        {
            if (sender == -1)
            {
                sender = Parameters.TryGetValue(SenderKey, out int? num) && num.HasValue ? num.Value : -1;
            }
            return sender;
        }
        set
        {
            Parameters[SenderKey] = value;
            sender = value;
        }
    }

    public object? CustomData
    {
        get
        {
            if (customData == null)
            {
                Parameters.TryGetValue(CustomDataKey, out customData);
            }
            return customData;
        }
        set
        {
            if (value != null)
            {
                Parameters[CustomDataKey] = value;
            }
            customData = value;
        }
    }

    public void Reset()
    {
        Code = 0;
        Parameters.Clear();
        sender = -1;
        customData = null;
    }

    public string ToStringFull()
    {
        return string.Format("Event {0}: {1} {2} ", Code, Sender, string.Join("," , Parameters.paramDict));
    }
}
