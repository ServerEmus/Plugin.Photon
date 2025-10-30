using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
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
            EventManager.SendEvent(ref client, new(), roomClient);
        }
        room.Clients.Add(client);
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
