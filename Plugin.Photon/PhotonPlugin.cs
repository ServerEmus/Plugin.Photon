using Plugin.Photon.Managers;
using ServerShared.Plugins;
using Serilog;

namespace Plugin.Photon;

internal class PhotonPlugin : Plugin<PhotonConfig>
{
    // We should always have this, otherwise server stopped and we removed every trace.
    public static PhotonPlugin Instance = default!;
    public override uint Priority => 0;
    public override string Name => "Photon";

    public override void Start()
    {
        Instance = this;
        if (Config == null)
            Log.Warning("Config is null!");
        else
        {
            Log.Information("Config: MasterServerAddress: {MasterServerAddress}", Config.MasterServerAddress);
        }
        ServerManager.Start();
    }
    public override void Stop()
    {
        ServerManager.Stop();
    }
}
