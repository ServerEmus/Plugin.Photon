using System.Net;
using System.Net.Sockets;
using Plugin.Photon.Managers;
using NetCoreServer;
using Serilog;

namespace Plugin.Photon.Servers;

public class NameServer(IPAddress address, int port) : PhotonUDPServer(nameof(NameServer), address, port)
{
    protected override void OnReceived(EndPoint endpoint, byte[] buffer, long offset, long size)
    {
        var buf = buffer.Skip((int)offset).Take((int)size).ToArray();
        Log.Information("Received on {UniqueName} from {EndPoint}", ServerName, endpoint);
        if (buf.Length == 0)
        {
            PacketManager.DisconnectClient(new(this, endpoint));
            ReceiveAsync();
            return;
        }
        PacketManager.IncommingProcess(new(this, endpoint), buf);
        ReceiveAsync();
    }
}
