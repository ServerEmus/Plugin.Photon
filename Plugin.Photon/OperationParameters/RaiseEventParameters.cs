using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class RaiseEventParameters(ParameterDictionary kv)
{
    public byte CachingOption = kv.TryGetObject<byte>(ParameterCode.Cache);
    public int[]? ActorList = kv.TryGetObject<int[]>(ParameterCode.ActorList);
    public byte InterestGroup = kv.TryGetObject<byte>(ParameterCode.Group);
    public ReceiverGroup ReceiverGroup = kv.TryGetObject<ReceiverGroup>(ParameterCode.ReceiverGroup);
    public byte EventCode = kv.TryGetObject<byte>(ParameterCode.Code);
    public object? Data = kv.TryGetObject<byte>(ParameterCode.Data);
}
