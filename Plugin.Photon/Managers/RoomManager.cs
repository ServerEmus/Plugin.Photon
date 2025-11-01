using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.OperationParameters;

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
        if (room.RoomOption != joinGameParameters.RoomOptionFlags && joinGameParameters.RoomOptionFlags != RoomOption.None)
            room.RoomOption = joinGameParameters.RoomOptionFlags;
        client.RoomActorId = currentActorNr;
        client.RoomName = room.Name;
        foreach (var roomClient in room.Clients)
        {
            // Send "Hey I joiend" Event.
            EventManager.SendEvent(client, new()
            { 
                Code = EventCode.Join,
                Sender = -1,
                Parameters =
                {
                    { ParameterCode.PlayerProperties, room.ActorsProperties[currentActorNr] },
                    { ParameterCode.ActorList, room.ActorsProperties.Keys.ToArray() }
                }
            }, roomClient);
        }
        room.Clients.Add(client);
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

        foreach (var roomClient in room.Clients.Where(c => c != client))
        {
            EventManager.SendEvent(client, new()
            {
                Code = EventCode.PropertiesChanged,
                Sender = -1,
                Parameters =
                    {
                        { ParameterCode.TargetActorNr, setProperties.ActorNumber },
                        { ParameterCode.Properties, setProperties.Properties }
                    }
            }, roomClient);
        }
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
