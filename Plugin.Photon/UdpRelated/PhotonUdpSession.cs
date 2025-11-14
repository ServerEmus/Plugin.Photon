using Plugin.Photon.ConnectionRelated;
using Plugin.Photon.Enums;
using Plugin.Photon.Serializables;
using ServerShared.Server;

namespace Plugin.Photon.UdpRelated;

internal class PhotonUdpSession(CoreUdpSession session) : BaseSession(ConnectionProtocol.Udp, session)
{
    public CoreUdpSession UdpSession { get; } = session;

    public Dictionary<byte, Channel> Channels { get; } = [];

    public class Channel
    {
        public byte ChannelId;
        public int LastReliableSequnceNumber;
        public int LastUnreliableSequnceNumber;
        // Packet and processing related.
        public Dictionary<int, List<CommandPacket>> FragmentPackets = [];
    }
}
