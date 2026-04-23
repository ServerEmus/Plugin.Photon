using NetCoreServer;
using Plugin.Photon.Datas;
using Plugin.Photon.Diagnostics;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.OperationParameters;
using Serilog;
using System.Collections;

namespace Plugin.Photon.Managers;

public static class RoomManager
{
    public const string DefaultLobbyName = "";
    public static readonly List<Room> Rooms = [];
    public const RoomOption DefaultRoomOptions = RoomOption.CheckUserOnJoin | RoomOption.DeleteCacheOnLeave | RoomOption.BroadcastPropsChangeToAll;

    public static bool IsRoomExist(string name) => Rooms.Any(x => x.Name == name);

    public static Room GetRoom(string name)
    {
        int idx = Rooms.FindIndex(x => x.Name == name);
        if (idx == -1)
        {
            Room room = new()
            {
                Name = name,
                RoomOption = DefaultRoomOptions,
                IsOpen = true,
                IsVisible = true,
                AutoCleanUp = true,
            };
            Rooms.Add(room);
            return room;
        }

        return Rooms[idx];
    }

    public static Room GetRoom(string name, string appId)
    {
        int idx = Rooms.FindIndex(x => x.Name == name && x.ConnectedAppId == appId);
        if (idx == -1)
        {
            Room room = new()
            {
                Name = name,
                ConnectedAppId = appId,
                RoomOption = DefaultRoomOptions,
                IsOpen = true,
                IsVisible = true,
                AutoCleanUp = true,
            };
            Rooms.Add(room);
            return room;
        }

        return Rooms[idx];
    }

    public static Room GetRoom(ClientData client)
    {
        string? roomName = client.RoomName;
        if (string.IsNullOrEmpty(roomName))
            roomName = DefaultLobbyName;

        return GetRoom(roomName, client.ClientAppId);
    }

    public static string GetNextNewRoom(string id)
    {
        foreach (var item in Rooms)
        {
            if (!item.IsOpen)
                continue;

            if (!item.IsVisible)
                continue;

            if (item.MaxPlayers != 0 && item.PlayerCount >= item.MaxPlayers)
                continue;

            return item.Name;
        }
        return id;
    }

    public static void ClearEmptyRooms()
    {
        List<Room> toClear = [];
        foreach (var room in Rooms)
        {
            if (room.Clients.Count != 0)
                continue;

            if (room.PlayerCount != 0)
                continue;

            toClear.Add(room);
        }

        foreach (var item in toClear)
            Rooms.Remove(item);

        toClear.Clear();
    }

    public static void ConnectDefaultRoom(ClientData client, string? lobbyName = null)
    {
        var roomName = lobbyName ?? DefaultLobbyName;
        Room room = GetRoom(roomName, client.ClientAppId);
        JoinRoom(room, client, out _);
    }

    public static int JoinRoom(Room room, ClientData client, out int currentActorNr)
    {
        currentActorNr = int.MinValue;
        if (!string.IsNullOrEmpty(room.ConnectedAppId) && client.ClientAppId != room.ConnectedAppId)
        {
            Log.Error("{Client} {ClientAppdId} tried to connect to a room {RoomName} with {RoomAppId}", client.Challenge, client.ClientAppId, room.Name, room.ConnectedAppId);
            return ErrorCode.GameClosed;
        }

        if (room.MaxPlayers != 0 && room.MaxPlayers < (room.PlayerCount + 1))
        {
            Log.Warning("Player tried to join a room that would exceed its player count. {MaxPlayers} {PlayerCount}", room.MaxPlayers, room.PlayerCount);
            return ErrorCode.GameFull;
        }

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceRooms)
            PhotonTrace.TraceRoom("join-room", $"room='{room.Name}'; appId='{room.ConnectedAppId}'; actor={room.ActorsProperties.Count + 1}; beforeClients={room.Clients.Count}; beforePlayers={room.PlayerCount}; clientChallenge={client.Challenge}");

        currentActorNr = room.ActorsProperties.Count + 1;
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        room.ActorsProperties[currentActorNr] = [];
        room.Clients.Add(client);
        room.PlayerCount++;
        NormalizeRoomState(room);

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceRooms)
            PhotonTrace.TraceRoom("join-room-ok", $"room='{room.Name}'; actor={currentActorNr}; afterClients={room.Clients.Count}; afterPlayers={room.PlayerCount}; actors=[{string.Join(",", room.ActorsProperties.Keys)}]");

        return ErrorCode.Ok;
    }

    public static void CreteGameRoom(ClientData client, CreateGameBaseProperties createGame, out int currentActorNr, out Room room)
    {
        room = GetRoom(createGame.RoomName!, client.ClientAppId);
        room.ConnectedAppId = client.ClientAppId;
        JoinRoom(room, client, out currentActorNr);
        room.ReadFromProperties(createGame.GameProperties);
        room.MasterClientId = currentActorNr;

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceRooms)
            PhotonTrace.TraceRoom("create-room", $"room='{room.Name}'; appId='{client.ClientAppId}'; actor={currentActorNr}; props={PhotonTrace.DumpObject(createGame.GameProperties)}");

        SendEventAsMasterOnDefault(client, new()
        {
            Code = EventCode.GameList,
            Parameters =
            {
                { ParameterCode.GameList, GetRoomList(client.ClientAppId) }
            }
        });
    }

    public static int JoinGameRoom(ClientData client, JoinGameCommonParameters joinGameParameters, out int currentActorNr, out Room room)
    {
        room = GetRoom(joinGameParameters.RoomName!, client.ClientAppId);
        if (room.Name == client.RoomName)
        {
            currentActorNr = client.RoomActorId;
            return ErrorCode.Ok;
        }

        int code = JoinRoom(room, client, out currentActorNr);
        if (code != ErrorCode.Ok)
            return code;

        room.ActorsProperties[currentActorNr] = joinGameParameters.PlayerProperties ?? [];
        room.ReadFromProperties(joinGameParameters.GameProperties);
        if (joinGameParameters.RoomOptionFlags != RoomOption.None)
            room.RoomOption = joinGameParameters.RoomOptionFlags;
        NormalizeRoomState(room);
        return ErrorCode.Ok;
    }

    public static void LeaveRoom(ClientData client)
    {
        if (string.IsNullOrEmpty(client.RoomName))
            return;

        if (!IsRoomExist(client.RoomName))
            return;

        var room = GetRoom(client.RoomName, client.ClientAppId);
        room.Clients.Remove(client);
        room.ActorsProperties.Remove(client.RoomActorId);
        room.PlayerCount--;
        NormalizeRoomState(room);

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceRooms)
            PhotonTrace.TraceRoom("leave-room", $"room='{room.Name}'; actor={client.RoomActorId}; afterClients={room.Clients.Count}; afterPlayers={room.PlayerCount}");

        SendLeave(client);

        ClearEmptyRooms();
    }

    public static void SendJoin(ClientData client)
    {
        var room = GetRoom(client);
        EventData eventData = new()
        {
            Code = EventCode.Join,
            Sender = client.RoomActorId,
            Parameters =
            {
                { ParameterCode.PlayerProperties, room.ActorsProperties[client.RoomActorId] },
                { ParameterCode.ActorList, room.ActorsProperties.Keys.ToArray() }
            }
        };

        foreach (var roomClient in room.Clients)
            EventManager.SendEvent(eventData, roomClient);
    }

    public static void SendLeave(ClientData client)
    {
        var room = GetRoom(client);

        int newMaster = room.MasterClientId;
        bool hasNewMaster = false;

        if (room.MasterClientId == client.RoomActorId && room.ActorsProperties.Count > 0)
        {
            hasNewMaster = true;
            newMaster = room.ActorsProperties.Keys.First();
        }

        EventData eventData = new()
        {
            Code = EventCode.Leave,
            Sender = client.RoomActorId,
        };

        eventData.Parameters.paramDict.Add(ParameterCode.IsInactive, false);

        if (hasNewMaster)
        {
            eventData.Parameters.Add(ParameterCode.MasterClientId, newMaster);
            room.MasterClientId = newMaster;
        }

        foreach (var roomClient in room.Clients)
            EventManager.SendEvent(eventData, roomClient);
    }


    public static void SendExistingStateToPeer(ClientData client)
    {
        var room = GetRoom(client);

        foreach (var actor in room.ActorsProperties)
        {
            if (actor.Key == client.RoomActorId)
                continue;

            EventData joinEvt = new()
            {
                Code = EventCode.Join,
                Sender = actor.Key,
                Parameters =
                {
                    { ParameterCode.PlayerProperties, actor.Value },
                    { ParameterCode.ActorList, room.ActorsProperties.Keys.ToArray() }
                }
            };
            EventManager.SendEvent(joinEvt, client);

            if (actor.Value != null && actor.Value.Count > 0)
            {
                EventData actorPropsEvt = new()
                {
                    Code = EventCode.PropertiesChanged,
                    Sender = actor.Key,
                    Parameters =
                    {
                        { ParameterCode.TargetActorNr, actor.Key },
                        { ParameterCode.Properties, actor.Value }
                    }
                };
                EventManager.SendEvent(actorPropsEvt, client);
            }
        }

        // JoinGame response already carries the authoritative room properties.
        // REPO is sensitive to extra sender=0 PropertiesChanged during bootstrap,
        // especially for *_voice_ rooms, so do not replay room props here.
    }

    private static bool ShouldAutoCacheStartupEvent(Room room, EventData eventData)
    {
        if (eventData == null)
            return false;

        bool isVoice = room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase);
        return eventData.Code switch
        {
            200 or 201 or 202 or 206 or 212 => true,
            203 => isVoice,
            _ => false,
        };
    }

    private static string? GetSnapshotKey(EventData eventData)
    {
        try
        {
            var payload = eventData.CustomData;
            if (payload is Hashtable ht)
            {
                object? o0 = ht.ContainsKey((byte)0) ? ht[(byte)0] : null;
                object? o5 = ht.ContainsKey((byte)5) ? ht[(byte)5] : null;
                object? o7 = ht.ContainsKey((byte)7) ? ht[(byte)7] : null;

                // Instantiate-style events must be de-duplicated by PhotonView/local object id,
                // not by sender. REPO otherwise receives duplicate scene/avatar objects
                // (for example view 5 / 2001 / 2007) and destroys/re-registers them.
                if (eventData.Code == 202 && o7 != null)
                    return $"202|view|{o7}|name|{o0}";

                if (eventData.Code == 200 && ht.ContainsKey((byte)0))
                    return $"200|view|{ht[(byte)0]}|op|{o5}";

                return $"{eventData.Code}|{eventData.Sender}|{o0}|{o5}|{o7}";
            }

            if (payload is object[] arr)
            {
                object? a0 = arr.Length > 0 ? arr[0] : null;
                object? a1 = arr.Length > 1 ? arr[1] : null;
                object? a2 = arr.Length > 2 ? arr[2] : null;
                return $"{eventData.Code}|{eventData.Sender}|{a0}|{a1}|{a2?.GetType().Name}";
            }

            if (payload != null)
                return $"{eventData.Code}|{eventData.Sender}|{payload.GetType().Name}|{payload}";

            return $"{eventData.Code}|{eventData.Sender}|null";
        }
        catch
        {
            return $"{eventData.Code}|{eventData.Sender}|fallback";
        }
    }

    private static bool ShouldUpsertSnapshot(EventData eventData)
    {
        return eventData.Code switch
        {
            200 or 202 or 212 or 203 => true,
            _ => false,
        };
    }

    private static object? ClonePayload(object? value)
    {
        if (value == null)
            return null;

        if (value is byte[] bytes)
            return bytes.ToArray();

        if (value is Hashtable ht)
        {
            Hashtable cloned = [];
            foreach (DictionaryEntry entry in ht)
                cloned[entry.Key] = ClonePayload(entry.Value);
            return cloned;
        }

        if (value is object[] arr)
        {
            object?[] cloned = new object?[arr.Length];
            for (int i = 0; i < arr.Length; i++)
                cloned[i] = ClonePayload(arr[i]);
            return cloned;
        }

        return value;
    }

    private static EventData CloneEvent(EventData src)
    {
        EventData clone = new()
        {
            Code = src.Code,
            Sender = src.Sender,
            CustomData = ClonePayload(src.CustomData),
        };

        foreach (var kv in src.Parameters)
            clone.Parameters[kv.Key] = ClonePayload(kv.Value);

        return clone;
    }

    private static void AddCachedEvent(Room room, EventData eventData)
    {
        var clone = CloneEvent(eventData);

        if (ShouldUpsertSnapshot(clone))
        {
            var key = GetSnapshotKey(clone);
            if (!string.IsNullOrEmpty(key))
            {
                int idx = room.CachedEvents.FindIndex(x => GetSnapshotKey(x) == key);
                if (idx >= 0)
                    room.CachedEvents[idx] = clone;
                else
                    room.CachedEvents.Add(clone);
            }
            else
            {
                room.CachedEvents.Add(clone);
            }
        }
        else
        {
            room.CachedEvents.Add(clone);
        }

        const int maxCached = 1024;
        if (room.CachedEvents.Count > maxCached)
            room.CachedEvents.RemoveRange(0, room.CachedEvents.Count - maxCached);
    }

    public static void TryAutoCacheStartupEvent(ClientData client, EventData eventData)
    {
        var room = GetRoom(client);
        if (!ShouldAutoCacheStartupEvent(room, eventData))
            return;

        AddCachedEvent(room, eventData);
    }


    private static int StableViewId(int actorNumber, int subId)
    {
        unchecked
        {
            int baseId = actorNumber * 1000000;
            return baseId + subId;
        }
    }

    private static void SendSyntheticRepoBootstrap(ClientData client)
    {
        var room = GetRoom(client);
        bool isVoice = room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase);
        int targetActor = client.RoomActorId;

        if (!isVoice)
        {
            foreach (var actor in room.Clients.Where(c => c.RoomActorId != targetActor).OrderBy(c => c.RoomActorId))
            {
                string nick = string.Empty;
                if (room.ActorsProperties.TryGetValue(actor.RoomActorId, out var props) && props.ContainsKey((byte)255) && props[(byte)255] != null)
                    nick = props[(byte)255]?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(nick))
                    nick = $"Player{actor.RoomActorId}";

                EventManager.SendEvent(new EventData
                {
                    Code = 202,
                    Sender = actor.RoomActorId,
                    CustomData = new Hashtable
                    {
                        {(byte)6, StableViewId(actor.RoomActorId, 1001)},
                        {(byte)7, 1001},
                        {(byte)4, new int[] {1001,1002,1003,1004,1005,1006}},
                        {(byte)0, "PlayerAvatar"}
                    },
                    Parameters = { {ParameterCode.Data, new Hashtable
                    {
                        {(byte)6, StableViewId(actor.RoomActorId, 1001)},
                        {(byte)7, 1001},
                        {(byte)4, new int[] {1001,1002,1003,1004,1005,1006}},
                        {(byte)0, "PlayerAvatar"}
                    } }, {ParameterCode.ActorNr, actor.RoomActorId} }
                }, client);

                EventManager.SendEvent(new EventData
                {
                    Code = 202,
                    Sender = actor.RoomActorId,
                    CustomData = new Hashtable
                    {
                        {(byte)6, StableViewId(actor.RoomActorId, 1007)},
                        {(byte)7, 1007},
                        {(byte)0, "Voice"}
                    },
                    Parameters = { {ParameterCode.Data, new Hashtable
                    {
                        {(byte)6, StableViewId(actor.RoomActorId, 1007)},
                        {(byte)7, 1007},
                        {(byte)0, "Voice"}
                    } }, {ParameterCode.ActorNr, actor.RoomActorId} }
                }, client);

                EventManager.SendEvent(new EventData
                {
                    Code = 200,
                    Sender = actor.RoomActorId,
                    CustomData = new Hashtable { {(byte)5, 5}, {(byte)4, new object[] { nick, actor.UserId ?? string.Empty }}, {(byte)2, StableViewId(actor.RoomActorId, 1001)}, {(byte)0, 1001} },
                    Parameters = { {ParameterCode.Data, new Hashtable { {(byte)5, 5}, {(byte)4, new object[] { nick, actor.UserId ?? string.Empty }}, {(byte)2, StableViewId(actor.RoomActorId, 1001)}, {(byte)0, 1001} } }, {ParameterCode.ActorNr, actor.RoomActorId} }
                }, client);
            }
        }
        else
        {
            // Do not synthesize Photon Voice bootstrap packets.
            // REPO's bundled Photon Voice expects its own binary payload layout and
            // throws InvalidCastException on synthetic 202/203 payloads.
            return;
        }
    }

    public static void ReceiveRoomCache(ClientData client)
    {
        var room = GetRoom(client);
        var ordered = room.CachedEvents
            .Where(cachedEvent => !(cachedEvent.Sender > 0 && cachedEvent.Sender == client.RoomActorId))
            .OrderBy(cachedEvent => cachedEvent.Code switch
            {
                202 => 1,
                200 => 2,
                212 => 3,
                201 => 4,
                206 => 5,
                203 => 6,
                _ => 10,
            })
            .ThenBy(cachedEvent => cachedEvent.Sender == 0 ? 0 : 1)
            .ToList();

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceRooms)
            PhotonTrace.TraceRoom("replay-cache", $"room='{room.Name}'; actor={client.RoomActorId}; cached={ordered.Count}; codes=[{string.Join(',', ordered.Select(x => x.Code))}]");

        foreach (var cachedEvent in ordered)
            EventManager.SendEvent(CloneEvent(cachedEvent), client);

        if (ordered.Count == 0 || (room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase) && ordered.Count < 3))
            SendSyntheticRepoBootstrap(client);
    }

    public static void NormalizeRoomState(Room room)
    {
        room.PlayerCount = room.Clients.Count;

        if (room.MasterClientId == 0 || !room.ActorsProperties.ContainsKey(room.MasterClientId))
            room.MasterClientId = room.ActorsProperties.Count > 0 ? room.ActorsProperties.Keys.Min() : 0;

        if (room.RoomOption == RoomOption.None)
            room.RoomOption = DefaultRoomOptions;

        if (room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase))
        {
            room.IsVisible = false;
            room.IsOpen = true;
            room.AutoCleanUp = true;
            room.MaxPlayers = 20;
            room.EmptyRoomTimeToLive = 0;
            room.PlayerTimeToLive = 2000;
            room.CustomProperties[GamePropertyKey.MaxPlayersInt] = 20;
            room.CustomProperties[GamePropertyKey.MaxPlayers] = (byte)20;
            room.CustomProperties[GamePropertyKey.IsOpen] = true;
            room.CustomProperties[GamePropertyKey.IsVisible] = false;
            room.CustomProperties[GamePropertyKey.PlayerCount] = room.PlayerCount;
            room.CustomProperties[GamePropertyKey.CleanupCacheOnLeave] = true;
            room.CustomProperties[GamePropertyKey.EmptyRoomTtl] = 0;
            room.CustomProperties[GamePropertyKey.PlayerTtl] = 2000;
            room.CustomProperties.Remove("server_name");
            room.CustomProperties.Remove("curScn");
            room.CustomProperties.Remove("PASSWORD");
            room.CustomProperties.Remove((byte)249);
            room.CustomProperties.Remove((byte)250);
            room.CustomProperties.Remove((byte)251);
            room.CustomProperties.Remove((byte)252);
        }
        else
        {
            if (room.MaxPlayers <= 0)
                room.MaxPlayers = 6;
            room.AutoCleanUp = false;
            room.CustomProperties[GamePropertyKey.PlayerCount] = room.PlayerCount;
            room.CustomProperties[GamePropertyKey.CleanupCacheOnLeave] = false;
        }
    }

    public static Hashtable BuildJoinGameProperties(Room room, bool includeCustom = true)
    {
        NormalizeRoomState(room);
        Hashtable props = room.WriteAllProperties(includeCustom);

        if (room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase))
        {
            props[GamePropertyKey.MaxPlayersInt] = 20;
            props[GamePropertyKey.MaxPlayers] = (byte)20;
            props[GamePropertyKey.IsOpen] = true;
            props[GamePropertyKey.IsVisible] = false;
            props[GamePropertyKey.PlayerCount] = room.PlayerCount;
            props[GamePropertyKey.CleanupCacheOnLeave] = true;
            props[GamePropertyKey.EmptyRoomTtl] = 0;
            props[GamePropertyKey.PlayerTtl] = 2000;
            props[GamePropertyKey.PropsListedInLobby] = Array.Empty<object>();
            props.Remove((byte)249);
            props.Remove((byte)251);
            props.Remove("server_name");
            props.Remove("curScn");
            props.Remove("PASSWORD");
            props.Remove((byte)200);
            props.Remove((byte)201);
        }

        return props;
    }

    public static Hashtable GetRoomList(string? appId = null)
    {
        Hashtable games = [];

        foreach (var item in Rooms)
        {
            if (string.IsNullOrEmpty(item.Name))
                continue;
            if (item.Name == "custom")
                continue;
            if (item.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase))
                continue;
            if (!string.IsNullOrEmpty(appId) && item.ConnectedAppId != appId)
                continue;
            if (!item.IsVisible)
                continue;

            games[item.Name] = item.WriteAllProperties(true);
        }

        return games;
    }

    public static void EventRoomCahcing(ClientData client, EventData eventData, EventCaching caching)
    {
        var room = GetRoom(client);
        switch (caching)
        {
            case EventCaching.DoNotCache:
                break;
            case EventCaching.MergeCache:
                break;
            case EventCaching.ReplaceCache:
                room.CachedEvents.RemoveAll(x => x.Code == eventData.Code && x.Sender == eventData.Sender);
                AddCachedEvent(room, eventData);
                break;
            case EventCaching.RemoveCache:
                break;
            case EventCaching.AddToRoomCache:
                AddCachedEvent(room, eventData);
                break;
            case EventCaching.AddToRoomCacheGlobal:
                eventData.Sender = 0;
                AddCachedEvent(room, eventData);
                break;
            case EventCaching.RemoveFromRoomCache:
                room.CachedEvents.RemoveAll(x => x.Code == eventData.Code);
                break;
            case EventCaching.RemoveFromRoomCacheForActorsLeft:
                room.CachedEvents.RemoveAll(x => x.Sender != 0 && room.Clients.All(c => c.RoomActorId != x.Sender));
                break;
            default:
                break;
        }
    }

    public static void SetProperties(ClientData client, SetPropertiesParameters setProperties)
    {
        var room = GetRoom(client);

        if (setProperties.ActorNumber == 0)
        {
            room.ReadFromProperties(setProperties.Properties);
            NormalizeRoomState(room);
        }
        else
        {
            if (room.ActorsProperties.TryGetValue(setProperties.ActorNumber, out Hashtable? value))
                value.Merge(setProperties.Properties);
        }

        if (!setProperties.Broadcast)
            return;

        EventData evt = new()
        {
            Code = EventCode.PropertiesChanged,
            Sender = client.RoomActorId,
        };
        if (setProperties.ActorNumber != 0)
            evt.Parameters.Add(ParameterCode.TargetActorNr, setProperties.ActorNumber);
        evt.Parameters.Add(ParameterCode.Properties, setProperties.Properties);

        SendEventWithRoom(client, evt);
    }

    public static void SendEventWithRoom(ClientData client, EventData data, List<ClientData>? filter = null, CommandType command = CommandType.Reliable)
    {
        var room = GetRoom(client);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        data.Sender = client.RoomActorId;

        if (ShouldAutoCacheStartupEvent(room, data))
            AddCachedEvent(room, data);

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceRooms && ShouldAutoCacheStartupEvent(room, data))
            PhotonTrace.TraceRoom("cache-room-event", $"room='{room.Name}'; sender={data.Sender}; code={data.Code}; cacheCount={room.CachedEvents.Count}");

        foreach (var roomClient in toSend)
            EventManager.SendEvent(data, roomClient, command);
    }

    public static void SendEventAsMaster(ClientData client, EventData data, List<ClientData>? filter = null)
    {
        var room = GetRoom(client);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
            EventManager.SendEvent(data, roomClient);
    }

    public static void SendEventAsMasterOnDefault(ClientData client, EventData data, List<ClientData>? filter = null)
    {
        var room = GetRoom(string.Empty, client.ClientAppId);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
            EventManager.SendEvent(data, roomClient);
    }
}
