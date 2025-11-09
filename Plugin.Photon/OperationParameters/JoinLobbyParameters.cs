using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class JoinLobbyParameters(ParameterDictionary kv)
{
    public string? LobbyName = kv.TryGetObject<string>(ParameterCode.LobbyName);
    public byte LobbyType = kv.TryGetObject<byte>(ParameterCode.LobbyType);
}
