using Plugin.Photon.ConnectionRelated;
using Plugin.Photon.Datas;
using Plugin.Photon.Serializables;
using Plugin.Photon.UdpRelated;

namespace Plugin.Photon.Managers;

public static class ConnectionManager
{
    public static void SendMessage(ClientData client, Message message, byte[] data, bool sentUnreliable = false)
    {
        switch (client.ConnectionProtocol)
        {
            case Enums.ConnectionProtocol.Udp:
                UdpSender.SendMessage(client.Challenge, message, data, sentUnreliable);
                break;
            case Enums.ConnectionProtocol.Tcp:
                break;
            case Enums.ConnectionProtocol.WebSocket:
                break;
            case Enums.ConnectionProtocol.WebSocketSecure:
                break;
            default:
                break;
        }
    }
}
