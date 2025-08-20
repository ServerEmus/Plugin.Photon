using NetCoreServer;
using Serilog;
using System.Net;
using System.Net.Sockets;

namespace Plugin.Photon.Servers;

public abstract class PhotonUDPServer(string serverName, int port) : UdpServer(IPAddress.Any, port)
{
    public string ServerName => serverName;
    protected override void OnStarted()
    {
        base.OnStarted();
        ReceiveAsync();
    }
    protected override void OnStopped()
    {
        base.OnStopped();
    }


    protected override void OnError(SocketError error)
    {
        Log.Error("ERROR! {sockError}", error);
        base.OnError(error);
    }
}
