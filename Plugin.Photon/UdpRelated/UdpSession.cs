using Plugin.Photon.Enums;
using Plugin.Photon.Ports;
using ServerShared.Server;

namespace Plugin.Photon.UdpRelated;

internal class UdpSession
{
    public CoreUdpSession Session { get; protected set; }
    public ServerConnection Connection { get; protected set; }

    public UdpSession(CoreUdpSession session)
    {
        Session = session;
        Connection = ConnectionPorts.GetConnectionType(ConnectionProtocol.Udp, session.Server.Port);
    }
}
