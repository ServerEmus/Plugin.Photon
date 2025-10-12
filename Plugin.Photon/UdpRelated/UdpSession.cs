using Plugin.Photon.Serializables;
using Plugin.Photon.Enums;
using Plugin.Photon.Ports;
using ServerShared.Server;

namespace Plugin.Photon.UdpRelated;

internal class UdpSession(CoreUdpSession session)
{
    public CoreUdpSession Session { get; protected set; } = session;
    public ServerConnection Connection { get; protected set; } = ConnectionPorts.GetConnectionType(ConnectionProtocol.Udp, session.Server.Port);

    public Datas.ClientData Client { get; protected set; } = new();

    // Packet and processing related.
    public Dictionary<int, List<CommandPacket>> FragmentPackets = [];

    public int LastReliableSequnceNumber;
    public int LastUnreliableSequnceNumber;
}
