using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class LeaveParameters(ParameterDictionary kv)
{
    public bool IsInactive = kv.TryGetObject<bool>(ParameterCode.IsInactive);
}
