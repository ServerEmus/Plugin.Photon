using Plugin.Photon.Enums;

namespace Plugin.Photon.Ports;

internal class ConnectionPorts
{
    public static readonly List<ServerPorts> Ports =
    [
        // UDP NEW
        new()
        {
            NameServer = 27000,
            MasterServer = 27001,
            GameServer = 27002,
            Protocol = ConnectionProtocol.Udp,
        },

        // UDP OLD
        new()
        {
            NameServer = 5058,
            MasterServer = 5055,
            GameServer = 5056,
            Protocol = ConnectionProtocol.Udp,
            IsOld = true,
        },

        // TCP
        new()
        {
            NameServer = 4533,
            MasterServer = 4530,
            GameServer = 4531,
            Protocol = ConnectionProtocol.Tcp,
        },

        // WS NEW
        new()
        {
            NameServer = 80,
            MasterServer = 80,
            GameServer = 80,
            Protocol = ConnectionProtocol.WebSocket,
        },

        // WS OLD
        new()
        {
            NameServer = 9093,
            MasterServer = 9090,
            GameServer = 9091,
            Protocol = ConnectionProtocol.WebSocket,
            IsOld = true,
        },

        // WSS NEW
        new()
        {
            NameServer = 433,
            MasterServer = 433,
            GameServer = 433,
            Protocol = ConnectionProtocol.WebSocketSecure,
        },

        // WSS OLD
        new()
        {
            NameServer = 19093,
            MasterServer = 19090,
            GameServer = 19091,
            Protocol = ConnectionProtocol.WebSocketSecure,
            IsOld = true,
        },
    ];

    public static ushort Get(ConnectionProtocol protocol, ServerConnection serverType)
    {
        ServerPorts? serverPort = Ports.FirstOrDefault(port => port.Protocol == protocol && port.IsOld != PhotonPlugin.Instance.Config.DisableOldPorts);
        ArgumentNullException.ThrowIfNull(serverPort);
        return serverPort.Get(serverType);
    }

    public static ServerConnection GetConnectionType(ConnectionProtocol protocol, int port)
    {
        ServerPorts? serverPort = Ports.FirstOrDefault(ports => ports.Protocol == protocol && 
        (ports.NameServer == port || ports.GameServer == port || ports.MasterServer == port)
        );
        if (serverPort == null)
            return ServerConnection.None;

        if (serverPort.NameServer == port)
            return ServerConnection.NameServer;

        if (serverPort.GameServer == port)
            return ServerConnection.GameServer;

        if (serverPort.MasterServer == port)
            return ServerConnection.MasterServer;

        return ServerConnection.None;
    }
}
