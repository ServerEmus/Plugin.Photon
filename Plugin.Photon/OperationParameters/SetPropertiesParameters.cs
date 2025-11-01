using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using System.Collections;

namespace Plugin.Photon.OperationParameters;

public class SetPropertiesParameters(ParameterDictionary kv)
{
    public Hashtable Properties = kv.TryGetObject<Hashtable>(ParameterCode.Properties) ?? [];
    public int ActorNumber = kv.TryGetValue<int>(ParameterCode.ActorNr);
    public bool Broadcast = kv.TryGetValue<bool>(ParameterCode.Broadcast);
    public Hashtable? ExpectedProperties = kv.TryGetObject<Hashtable>(ParameterCode.ExpectedValues);
}
