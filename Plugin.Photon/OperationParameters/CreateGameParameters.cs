using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using System.Collections;

namespace Plugin.Photon.OperationParameters;

public class CreateGameParameters(ParameterDictionary kv) : CreateGameBaseProperties(kv)
{
    public Hashtable? PlayerProperties = kv.TryGetObject<Hashtable>(ParameterCode.PlayerProperties);
    public bool Broadcast = kv.TryGetObject<bool>(ParameterCode.Broadcast);
    public Hashtable? Properties = kv.TryGetObject<Hashtable>(ParameterCode.Properties);
    public bool CleanupCacheOnLeave = kv.TryGetObject<bool>(ParameterCode.CleanupCacheOnLeave);
    public bool CheckUserOnJoin = kv.TryGetObject<bool>(ParameterCode.CheckUserOnJoin);
    public int PlayerTTL = kv.TryGetObject<int>(ParameterCode.PlayerTTL);
    public int EmptyRoomTTL = kv.TryGetObject<int>(ParameterCode.EmptyRoomTTL);
    public bool SuppressRoomEvents = kv.TryGetObject<bool>(ParameterCode.SuppressRoomEvents);
    public string[] Plugins = kv.TryGetObject<string[]>(ParameterCode.Plugins) ?? [];
    public bool PublishUserId = kv.TryGetObject<bool>(ParameterCode.PublishUserId);
    public RoomOption RoomOptionFlags = kv.TryGetObject<RoomOption>(ParameterCode.RoomOptionFlags);
}   
