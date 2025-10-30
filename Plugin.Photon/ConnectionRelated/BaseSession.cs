using ModdableWebServer.Interfaces;
using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Ports;

namespace Plugin.Photon.ConnectionRelated;

public abstract class BaseSession(ConnectionProtocol protocol, ISession session)
{
    public ISession Session { get; } = session;
    public ConnectionProtocol Protocol { get; } = protocol;
    public ServerConnection Connection { get; } = ConnectionPorts.GetConnectionType(protocol, session.IServer.Port);
    public ClientData Client { get; } = new();
}
