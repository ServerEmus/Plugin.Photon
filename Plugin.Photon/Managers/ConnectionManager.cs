using Plugin.Photon.ConnectionRelated;
using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Serializables;
using Plugin.Photon.UdpRelated;

namespace Plugin.Photon.Managers;

public static class ConnectionManager
{
    public static void SendMessage(ClientData client, Message message, byte[] data, CommandType command = CommandType.Reliable)
    {
        switch (client.ConnectionProtocol)
        {
            case Enums.ConnectionProtocol.Udp:
                UdpSender.SendMessage(client.Challenge, message, data, command);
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
