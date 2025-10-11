using Plugin.Photon.Enums;

namespace Plugin.Photon.Ports;

public class ServerPorts
{
    public ConnectionProtocol Protocol;
    public ushort NameServer;
    public ushort MasterServer;
    public ushort GameServer;
    public bool IsOld;
    public ushort Get(ServerConnection serverType)
    {
        return serverType switch 
        {
            ServerConnection.MasterServer => MasterServer,
            ServerConnection.GameServer => GameServer,
            ServerConnection.NameServer => NameServer,
            _ => throw new ArgumentOutOfRangeException(nameof(serverType), serverType, null)
        };
    }
}
