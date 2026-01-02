using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.Managers;

public static class EventManager
{
    public static void SendEvent(EventData eventData, ClientData target, CommandType command = CommandType.Reliable)
    {
        using MemoryStream ms = new();
        using BinaryWriter writer = new(ms);
        target.CoreProtocol.SerializeEventData(writer, eventData, false);
        ConnectionManager.SendMessage(target, new()
        { 
            //IsEncrypted = true,
            Type = Enums.MessageType.Event,
        }, ms.ToArray(), command);
    }
}
