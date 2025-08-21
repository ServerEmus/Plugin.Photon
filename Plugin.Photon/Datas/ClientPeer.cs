using Plugin.Photon.Protocols;
using Plugin.Photon.Servers;
using System.Net;

namespace Plugin.Photon.Datas;

public class ClientPeer
{
    public short PeerId;
    public int Challenge;
    public string? UserId;
    public Dictionary<Guid, int> LastUnreliableSequence = [];
    public Dictionary<Guid, int> LastReliableSequence = [];
    public CoreProtocol CoreProtocol = Protocol.ProtocolDefault;
    public List<ClientConnection> Connections = [];

    public int LastConnectionIndex = -1;

    internal byte[] ClientVersion = new byte[4];

    public ClientConnection? GetLastConnection()
    {
        if (LastConnectionIndex == -1)
            return null;
        if (Connections.Count < LastConnectionIndex)
            return null;
        return Connections[LastConnectionIndex];
    }

    public class ClientConnection(PhotonUDPServer server, EndPoint endPoint)
    {
        public PhotonUDPServer Server = server;
        public EndPoint EndPoint = endPoint;

        public override string ToString()
        {
            return $"Server: {Server} EndPoint: {EndPoint}";
        }
    }
}
