using Plugin.Photon.Datas;
using System.Collections;

namespace Plugin.Photon.Managers;

public static class RoomManager
{
    public static readonly List<Room> Rooms = [];

    public static bool IsRoomExist(string name) => Rooms.Any(x => x.Name == name);

    public static void JoinRoom(ClientData client, string name, Hashtable properties) // 
    {
        var game = GetRoom(name);
        game.ReadFromProperties(properties);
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
