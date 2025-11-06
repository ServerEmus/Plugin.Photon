using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.OperationParameters;
using Serilog;

namespace Plugin.Photon.Managers;

public static class RoomManager
{
    public static readonly List<Room> Rooms = [];

    public static bool IsRoomExist(string name) => Rooms.Any(x => x.Name == name);

    public static void CreteRoom(ClientData client, CreateGameBaseProperties createGame, out int currentActorNr, out Room room)
    {
        room = GetRoom(createGame.RoomName!);
        currentActorNr = room.ActorsProperties.Count + 1;
        room.ActorsProperties[currentActorNr] = [];
        room.ReadFromProperties(createGame.GameProperties);
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        room.Clients.Add(client);
    }

    public static void JoinRoom(ClientData client, JoinGameCommonParameters joinGameParameters, out int currentActorNr, out Room room)
    {
        room = GetRoom(joinGameParameters.RoomName!);
        currentActorNr = room.ActorsProperties.Count + 1;
        room.ActorsProperties[currentActorNr] = joinGameParameters.PlayerProperties ?? [];
        room.ReadFromProperties(joinGameParameters.GameProperties);
        Log.Information("Old RoomOption: {RO}, new one: {NRO}", room.RoomOption, joinGameParameters.RoomOptionFlags);
        if (room.RoomOption != joinGameParameters.RoomOptionFlags && joinGameParameters.RoomOptionFlags != RoomOption.None)
            room.RoomOption = joinGameParameters.RoomOptionFlags;
        Log.Information("new one: {NRO}", room.RoomOption);
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        room.Clients.Add(client);
        SendJoin(client); // add timing.
    }

    public static void SendJoin(ClientData client)
    {
        var room = GetRoom(client.RoomName!);
        foreach (var roomClient in room.Clients.Where(x=> x != client))
        {
            // Send "Hey I joiend" Event.
            EventManager.SendEvent(client, new()
            {
                Code = EventCode.Join,
                Sender = -1,
                Parameters =
                {
                    { ParameterCode.PlayerProperties, room.ActorsProperties[client.RoomActorId] },
                    { ParameterCode.ActorList, room.ActorsProperties.Keys.ToArray() }
                }
            }, roomClient);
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
            if (room.ActorsProperties.TryGetValue(setProperties.ActorNumber, out System.Collections.Hashtable? value))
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

    public static void SendEventWithRoom(ClientData client, EventData data, List<ClientData>? filter = null)
    {
        var room = GetRoom(client.RoomName!);

        List<ClientData> toSend = [.. room.Clients.Where(c => c != client)];
        if (filter != null)
            toSend = filter;

        foreach (var roomClient in toSend)
        {
            EventManager.SendEvent(client, data, roomClient);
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
