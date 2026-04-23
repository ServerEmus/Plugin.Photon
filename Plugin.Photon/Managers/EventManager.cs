using Plugin.Photon.Datas;
using Plugin.Photon.Diagnostics;
using Plugin.Photon.Enums;
using Plugin.Photon.UdpRelated;

namespace Plugin.Photon.Managers;

public static class EventManager
{
    public static void SendEvent(EventData eventData, ClientData target, CommandType command = CommandType.Reliable)
    {
        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceEvents)
            PhotonTrace.TraceEvent("send", target, eventData, $"command={command}");
        using MemoryStream ms = new();
        using BinaryWriter writer = new(ms);
        target.CoreProtocol.SerializeEventData(writer, eventData, false);
        ConnectionManager.SendMessage(target, new()
        { 
            //IsEncrypted = true,
            Type = Enums.MessageType.Event,
        }, ms.ToArray(), command);

        if (target.ConnectionProtocol == ConnectionProtocol.Udp)
            UdpSender.SendQueue(target.Challenge);
    }
}
