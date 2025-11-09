using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class FindFriendsParameters(ParameterDictionary kv)
{
    public string[] FriendsRequestList = kv.TryGetObject<string[]>(ParameterCode.FindFriendsRequestList) ?? [];
    public FindFriendsOption Option = kv.TryGetObject<FindFriendsOption>(ParameterCode.FindFriendsOptions);
}
