using NetCoreServer;
using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.OperationParameters;
using Serilog;
using System.Collections;

namespace Plugin.Photon.Managers;

public static class RoomManager
{
    public static readonly List<Room> Rooms = [];

    public static bool IsRoomExist(string name) => Rooms.Any(x => x.Name == name);

    public static Room GetRoom(string name)
    {
        int idx = Rooms.FindIndex(x => x.Name == name);
        if (idx == -1)
        {
            Room room = new()
            {
                Name = name,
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
                ConnectedAppId = appId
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
        {
            roomName = "default";
        }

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

            if (item.MaxPlayers != 0 && item.MaxPlayers >= item.PlayerCount)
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

    public static void ConnectDefaultRoom(ClientData client)
    {
        Room room = GetRoom(client);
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

        currentActorNr = room.ActorsProperties.Count + 1;
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        room.ActorsProperties[currentActorNr] = [];
        room.Clients.Add(client);
        room.PlayerCount++;

        return ErrorCode.Ok;
    }

    public static void CreteGameRoom(ClientData client, CreateGameBaseProperties createGame, out int currentActorNr, out Room room)
    {
        room = GetRoom(createGame.RoomName!);
        room.ConnectedAppId = client.ClientAppId;
        JoinRoom(room, client, out currentActorNr);
        room.ReadFromProperties(createGame.GameProperties);
        room.MasterClientId = currentActorNr;

        SendEventAsMasterOnDefault(client, new()
        {
            Code = EventCode.GameList,
            Parameters =
            {
                { ParameterCode.GameList, GetRoomList() }
            }
        });
    }

    public static int JoinGameRoom(ClientData client, JoinGameCommonParameters joinGameParameters, out int currentActorNr, out Room room)
    {
        room = GetRoom(joinGameParameters.RoomName!);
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
        return ErrorCode.Ok;
    }

    public static void LeaveRoom(ClientData client)
    {
        if (string.IsNullOrEmpty(client.RoomName))
            return;

        if (!IsRoomExist(client.RoomName))
            return;

        var room = GetRoom(client.RoomName);
        room.Clients.Remove(client);
        room.ActorsProperties.Remove(client.RoomActorId);
        room.PlayerCount--;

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
        {
            EventManager.SendEvent(eventData, roomClient);
        }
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

        // Adding inactive as like this, bypassing stupid restriction with wrapping the bool.
        eventData.Parameters.paramDict.Add(ParameterCode.IsInactive, false);

        if (hasNewMaster)
        {
            eventData.Parameters.Add(ParameterCode.MasterClientId, newMaster);
            room.MasterClientId = newMaster;
        }
            

        foreach (var roomClient in room.Clients)
        {
            EventManager.SendEvent(eventData, roomClient);
        }
    }

    public static void ReceiveRoomCache(ClientData client)
    {
        var room = GetRoom(client);
        foreach (var cachedEvent in room.CachedEvents)
        {
            EventManager.SendEvent(cachedEvent, client);
        }
    }

    public static Hashtable GetRoomList()
    {
        Hashtable games = [];

        foreach (var item in Rooms)
        {
            if (string.IsNullOrEmpty(item.Name))
            {
                Log.Information("Empty room name!");
                continue;
            }
            games.Add(item.Name, item.WriteAllProperties(true));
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
                break;
            case EventCaching.RemoveCache:
                break;
            case EventCaching.AddToRoomCache:
                room.CachedEvents.Add(eventData);
                break;
            case EventCaching.AddToRoomCacheGlobal:
                break;
            case EventCaching.RemoveFromRoomCache:
                {
                    room.CachedEvents.Remove(eventData);
                    var found = room.CachedEvents.FirstOrDefault(x => x.Code == eventData.Code);
                    if (found != null)
                        room.CachedEvents.Remove(found);
                }
                
                break;
            case EventCaching.RemoveFromRoomCacheForActorsLeft:
                break;
            case EventCaching.SliceIncreaseIndex:
                break;
            case EventCaching.SliceSetIndex:
                break;
            case EventCaching.SlicePurgeIndex:
                break;
            case EventCaching.SlicePurgeUpToIndex:
                break;
            default:
                break;
        }
    }


    public static void SetProperties(ClientData client, SetPropertiesParameters setProperties)
    {
        var room = GetRoom(client);

        // whenever properties are sent in-room, they can be broadcast as event (which we handle here)
        // we get PLAYERproperties if actorNr > 0 or ROOMproperties if actorNumber is not set or 0
        if (setProperties.ActorNumber == 0)
        {
            room.ReadFromProperties(setProperties.Properties);
        }
        else
        {
            if (room.ActorsProperties.TryGetValue(setProperties.ActorNumber, out Hashtable? value))
            {
                value.Merge(setProperties.Properties);
            }
        }

        if (!setProperties.Broadcast)
            return;

        SendEventWithRoom(client, new()
        {
            Code = EventCode.PropertiesChanged,
            Sender = -1,
            Parameters =
            {
                { ParameterCode.TargetActorNr, setProperties.ActorNumber },
                { ParameterCode.Properties, setProperties.Properties }
            }
        });
    }

    public static void SendEventWithRoom(ClientData client, EventData data, List<ClientData>? filter = null, CommandType command = CommandType.Reliable)
    {
        var room = GetRoom(client);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
        {
            data.Sender = client.RoomActorId;
            EventManager.SendEvent(data, roomClient, command);
        }
    }

    public static void SendEventAsMaster(ClientData client, EventData data, List<ClientData>? filter = null)
    {
        var room = GetRoom(client);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
        {
            EventManager.SendEvent(data, roomClient);
        }
    }

    public static void SendEventAsMasterOnDefault(ClientData client, EventData data, List<ClientData>? filter = null)
    {
        var room = GetRoom(string.Empty, client.ClientAppId);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
        {
            EventManager.SendEvent(data, roomClient);
        }
    }
}
