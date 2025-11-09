using Plugin.Photon.Datas;

namespace Plugin.Photon.Managers;

public static class EventManager
{
    public static void SendEvent(EventData eventData, ClientData target, bool sentUnreliable = false)
    {
        using MemoryStream ms = new();
        using BinaryWriter writer = new(ms);
        target.CoreProtocol.SerializeEventData(writer, eventData, false);
        ConnectionManager.SendMessage(target, new()
        { 
            //IsEncrypted = true,
            Type = Enums.MessageType.Event,
        }, ms.ToArray(), sentUnreliable);
    }
}
