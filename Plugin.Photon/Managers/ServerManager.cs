using Plugin.Photon.Servers;
using NetCoreServer;

namespace Plugin.Photon.Managers;

public static class ServerManager
{
    static readonly List<UdpServer> UDPServers = 
    [
        new NameServer(System.Net.IPAddress.Loopback, 5058),
        new MasterGameServer(System.Net.IPAddress.Loopback, 5055),
        new GameServer("Game", System.Net.IPAddress.Loopback, 5000),
        new GameServer("Voice", System.Net.IPAddress.Loopback, 5001),
    ];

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
