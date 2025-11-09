using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using System.Collections;

namespace Plugin.Photon.OperationParameters;

public class JoinGameCommonParameters(ParameterDictionary kv) : CreateGameBaseProperties(kv)
{
    public Hashtable? PlayerProperties = kv.TryGetObject<Hashtable>(ParameterCode.PlayerProperties);
    public JoinMode JoinMode = kv.TryGetObject<JoinMode>(ParameterCode.JoinMode);
    public RoomOption RoomOptionFlags = kv.TryGetObject<RoomOption>(ParameterCode.RoomOptionFlags);
}
