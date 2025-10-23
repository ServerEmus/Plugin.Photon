using Plugin.Photon.Datas;
using Plugin.Photon.Operations;

namespace Plugin.Photon.OperationParameters;

public class ServerSettingsParameters(ParameterDictionary kv)
{
    public bool ReceiveLobbyStats = kv.TryGetObject<bool>(0);
}
