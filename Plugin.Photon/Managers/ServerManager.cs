using Plugin.Photon.Servers;
using NetCoreServer;

namespace Plugin.Photon.Managers;

public static class ServerManager
{
    static readonly List<UdpServer> UDPServers = 
    [
        // Old UDP Related servers.
        new NameServer(System.Net.IPAddress.Loopback, 5058),
        new MasterGameServer(System.Net.IPAddress.Loopback, 5056),

        // New UDP Related servers.
        new NameServer(System.Net.IPAddress.Loopback, 27000),
        new MasterGameServer(System.Net.IPAddress.Loopback, 27002),

        // Custom Game Server ports
        new GameServer("Game", System.Net.IPAddress.Loopback, 5000),
        new GameServer("Voice", System.Net.IPAddress.Loopback, 5001),
    ];

    // TODO: TCP server port: 4533
    // TODO: WS Server.
    /*
     TODO:
        Add TCP, WS , WSS server communication.
        TCP Port: 5433
        WS Ports: NameServer = 9093, MasterServer = 9090, NameServer = 80, MasterServer = 80
        WSS Ports: NameServer = 19093, MasterServer = 19090, NameServer = 433, MasterServer = 443
     
     */

    public static void Start()
    {
        foreach (var server in UDPServers)
        {
            server.Start();
        }
    }

    public static void Stop()
    {
        foreach (var server in UDPServers)
        {
            server.Stop();
        }
    }
}
