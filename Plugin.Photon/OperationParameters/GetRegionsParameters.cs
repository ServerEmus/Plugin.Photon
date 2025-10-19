using Plugin.Photon.Datas;

namespace Plugin.Photon.OperationParameters;

public class GetRegionsParameters(ParameterDictionary kv)
{
    public string? AppId = kv.TryGetObject<string>(ParameterCode.ApplicationId);
}
