using Plugin.Photon.Managers;
using Serilog;
using ServerShared.Plugins;

namespace Plugin.Photon;

internal class PhotonPlugin : ServerPlugin<PhotonConfig>
{
    // We should always have this, otherwise server stopped and we removed every trace.
    public static PhotonPlugin Instance = default!;
    public override uint Priority => 0;
    public override string Name => "Photon";

    public override void Start()
    {
        Instance = this;
        Log.Information("len: {len}", Serializables.CommandPacket.ConnectPacket.Length);
        ServerManager.Start();

    }
    public override void Stop()
    {
        ServerManager.Stop();
    }
}
