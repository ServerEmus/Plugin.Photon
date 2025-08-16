using Plugin.Photon.Managers;
using Serilog;
using System.Net;

namespace Plugin.Photon.Servers;

public class MasterGameServer(IPAddress address, int port) : PhotonUDPServer(nameof(MasterGameServer), address, port)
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
        if (buf.Length >= 12 && Convert.ToHexString(buf[..12]) == "7D7D7D7D7D7D7D7D7D7D7D7D")
        {
            //Log.Information("PING!");
            Send(endpoint, buf);
            ReceiveAsync();
            return;
        }
        PacketManager.IncommingProcess(new(this, endpoint), buf);
        ReceiveAsync();
    }
}
