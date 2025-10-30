using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class JoinRandomGameParameters(ParameterDictionary kv) : JoinGameCommonParameters(kv)
{
    public MatchingType MatchingType = kv.TryGetObject<MatchingType>(ParameterCode.MatchMakingType);
    public string? LobbySqlData = kv.TryGetObject<string>(ParameterCode.Data);
    public bool MayQueue = kv.TryGetObject<bool>(ParameterCode.AllowRepeats);
}
