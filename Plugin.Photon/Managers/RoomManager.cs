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

    public static string GetRoomIdWithSameGameProps(string id, CreateGameBaseProperties props)
    {
        if (props.GameProperties == null)
            return id;
        object[] RoomProps = (object[])props.GameProperties[GamePropertyKey.PropsListedInLobby]!;
        if (RoomProps.Length == 0)
            return id;
        Hashtable Properties = [];
        foreach (var item in RoomProps)
        {
            if (props.GameProperties.ContainsKey(item))
            {
                object val = props.GameProperties[item]!;
                Properties.Add(item, val);
                Log.Debug("Adding Room prop: {item} {value}", item, val);
            }
                
        }

        bool found = false;
        foreach (var item in Rooms)
        {
            if (item.CustomProperties.Count == 0)
                continue;

            foreach (var prop in Properties.Keys)
            {
                if (!item.CustomProperties.ContainsKey(prop))
                {
                    Log.Debug("{value} not found in rooms custom properties", prop);
                    found = false;
                    break;
                }

                object? val = item.CustomProperties[prop];
                object? propVal = Properties[prop];

                if (val == null || propVal == null)
                {
                    Log.Debug("val or propVal is null! {val} {propval}", val == null, propVal == null);
                    found = false;
                    break;
                }

                if (!val.Equals(propVal))
                {
                    Log.Debug("{value} not same! {in} {out}", prop, val, propVal);
                    found = false;
                    break;
                }

                found = true;
            }

            if (!found)
                continue;
            Log.Debug("Returning room: {room}", item.Name);
            return item.Name;
        }
        return id;
    }

    public static void CreteRoom(ClientData client, CreateGameBaseProperties createGame, out int currentActorNr, out Room room)
    {
        room = GetRoom(createGame.RoomName!);
        room.ConnectedAppId = client.ClientAppId;
        currentActorNr = room.ActorsProperties.Count + 1;
        room.ActorsProperties[currentActorNr] = [];
        room.ReadFromProperties(createGame.GameProperties);
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        room.MasterClientId = currentActorNr;
        room.Clients.Add(client);
        room.PlayerCount++;
    }

    public static void JoinRoom(ClientData client, JoinGameCommonParameters joinGameParameters, out int currentActorNr, out Room room)
    {
        room = GetRoom(joinGameParameters.RoomName!);
        currentActorNr = room.ActorsProperties.Count + 1;
        room.ActorsProperties[currentActorNr] = joinGameParameters.PlayerProperties ?? [];
        room.ReadFromProperties(joinGameParameters.GameProperties);
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        room.PlayerCount++;
        room.Clients.Add(client);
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
        // send Leave?

        SendLeave(client);
    }

    public static void SendJoin(ClientData client)
    {
        var room = GetRoom(client.RoomName!);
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
            // Send "Hey I joiend" Event.
            EventManager.SendEvent(client, eventData, roomClient);
        }
    }

    public static void SendLeave(ClientData client)
    {
        var room = GetRoom(client.RoomName!);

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
            Parameters =
            {
                { ParameterCode.IsInactive, false },
                { ParameterCode.ActorList,  room.ActorsProperties.Keys.ToArray() }
            }
        };

        if (hasNewMaster)
        {
            eventData.Parameters.Add(ParameterCode.MasterClientId, newMaster);
            room.MasterClientId = newMaster;
        }
            

        foreach (var roomClient in room.Clients)
        {
            EventManager.SendEvent(client, eventData, roomClient);
        }
    }

    public static void ReceiveRoomCache(ClientData client)
    {
        var room = GetRoom(client.RoomName!);
        foreach (var cachedEvent in room.CachedEvents)
        {
            EventManager.SendEvent(client, cachedEvent, client);
        }
    }

    public static void EventRoomCahcing(ClientData client, EventData eventData, EventCaching caching)
    {
        var room = GetRoom(client.RoomName!);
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
                room.CachedEvents.Remove(eventData);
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
        var room = GetRoom(client.RoomName!);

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

    public static void SendEventWithRoom(ClientData client, EventData data, List<ClientData>? filter = null, bool sentUnreliable = false)
    {
        var room = GetRoom(client.RoomName!);

        List<ClientData> toSend = room.Clients;
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
        {
            data.Sender = client.RoomActorId;
            EventManager.SendEvent(client, data, roomClient, sentUnreliable);
        }
    }

    public static List<ClientData> GetPeersFromReceiveGroup(string id, ReceiverGroup receiveGroup, ClientData peer)
    {
        var room = GetRoom(id);

        return receiveGroup switch
        {
            ReceiverGroup.Others => [.. room.Clients.Where(x => x != peer)],
            ReceiverGroup.All => room.Clients,
            ReceiverGroup.MasterClient => [.. room.Clients.Where(x => x.RoomActorId == room.MasterClientId)],
            _ => [],
        };
    }

    public static List<ClientData> GetPeersFromInterestGroup(string id, byte interestGroup)
    {
        var room = GetRoom(id);
        if (room.Groups.TryGetValue(interestGroup, out var clientPeers) && clientPeers != null)
            return clientPeers;
        return [];
    }

    public static List<ClientData> GetPeersFromActorList(string id, int[] actorList)
    {
        var room = GetRoom(id);
        List<ClientData> peers = [];
        foreach (var item in actorList)
        {
            peers.Add(room.Clients.ElementAt(1 + item));
        }
        return peers;
    }

    public static List<ClientData> GetPeersFromRoom(string id)
    {
        var room = GetRoom(id);
        return room.Clients;
    }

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

}
