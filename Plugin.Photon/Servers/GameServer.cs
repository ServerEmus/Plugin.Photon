using Plugin.Photon.Managers;
using Serilog;
using System.Net;

namespace Plugin.Photon.Servers;

public class GameServer(int port) : PhotonUDPServer(nameof(GameServer), port)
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
