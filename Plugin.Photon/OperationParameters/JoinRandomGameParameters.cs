using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using System.Collections;

namespace Plugin.Photon.OperationParameters;

public class JoinRandomGameParameters(ParameterDictionary kv)
{
    public Hashtable? GameProperties = kv.TryGetObject<Hashtable>(ParameterCode.GameProperties);
    public Hashtable? PlayerProperties = kv.TryGetObject<Hashtable>(ParameterCode.PlayerProperties);
    public MatchingType MatchingType = kv.TryGetObject<MatchingType>(ParameterCode.MatchMakingType);
    public string? LobbyName = kv.TryGetObject<string>(ParameterCode.LobbyName);
    public byte LobbyType = kv.TryGetObject<byte>(ParameterCode.LobbyType);
    public string? LobbySqlData = kv.TryGetObject<string>(ParameterCode.Data);
    public string[] ExpectedUsers = kv.TryGetObject<string[]>(ParameterCode.Add) ?? [];
    public object? Ticket = kv.TryGetObject(ParameterCode.Ticket);
    public JoinMode JoinMode = kv.TryGetObject<JoinMode>(ParameterCode.JoinMode);
    public bool MayQueue = kv.TryGetObject<bool>(ParameterCode.AllowRepeats);
    public string? RoomName = kv.TryGetObject<string>(ParameterCode.RoomName);
    public RoomOption RoomOption = kv.TryGetObject<RoomOption>(ParameterCode.RoomOptionFlags);
}
