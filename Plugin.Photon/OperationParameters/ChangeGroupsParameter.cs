using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class ChangeGroupsParameter(ParameterDictionary kv)
{
    public byte[]? GroupsToAdd = kv.TryGetObject<byte[]>(ParameterCode.Add);
    public byte[]? GroupsToRemove = kv.TryGetObject<byte[]>(ParameterCode.Remove);
}
