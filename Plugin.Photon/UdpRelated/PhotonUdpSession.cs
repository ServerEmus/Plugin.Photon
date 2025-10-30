using Plugin.Photon.ConnectionRelated;
using Plugin.Photon.Enums;
using Plugin.Photon.Serializables;
using ServerShared.Server;

namespace Plugin.Photon.UdpRelated;

internal class PhotonUdpSession(CoreUdpSession session) : BaseSession(ConnectionProtocol.Udp, session)
{
    public CoreUdpSession UdpSession { get; } = session;

    // Packet and processing related.
    public Dictionary<int, List<CommandPacket>> FragmentPackets = [];

    public int LastReliableSequnceNumber;
    public int LastUnreliableSequnceNumber;
}
