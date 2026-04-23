using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using System.Collections;

namespace Plugin.Photon.OperationParameters;

public class CreateGameBaseProperties(ParameterDictionary kv)
{
    public string? RoomName = kv.TryGetObject<string>(ParameterCode.RoomName);
    public string? GameId = kv.TryGetObject<string>(ParameterCode.GameId);
    public string? LobbyName = kv.TryGetObject<string>(ParameterCode.LobbyName);
    public byte LobbyType = kv.TryGetObject<byte>(ParameterCode.LobbyType);
    public object? Ticket = kv.TryGetObject(ParameterCode.Ticket);
    public string[] ExpectedUsers = kv.TryGetObject<string[]>(ParameterCode.Add) ?? [];
    public Hashtable? GameProperties = kv.TryGetObject<Hashtable>(ParameterCode.GameProperties);
}
