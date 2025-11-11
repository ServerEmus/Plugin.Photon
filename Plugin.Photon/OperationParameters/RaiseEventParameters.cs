using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class RaiseEventParameters(ParameterDictionary kv)
{
    public byte CachingOption = kv.TryGetValue<byte>(ParameterCode.Cache);
    public int[]? ActorList = kv.TryGetObject<int[]>(ParameterCode.ActorList);
    public byte InterestGroup = kv.TryGetValue<byte>(ParameterCode.Group);
    public ReceiverGroup ReceiverGroup = (ReceiverGroup)kv.TryGetValue<byte>(ParameterCode.ReceiverGroup);
    public byte EventCode = kv.TryGetValue<byte>(ParameterCode.Code);
    public object? Data = kv.TryGetObject(ParameterCode.Data);
}
