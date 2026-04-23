using Plugin.Photon.Diagnostics;
using Plugin.Photon.Managers;
using ServerShared.Plugins;

namespace Plugin.Photon;

internal class PhotonPlugin : ServerPlugin<PhotonConfig>
{
    public static PhotonPlugin Instance = default!;
    public static PhotonConfig Cfg = default!;
    public override uint Priority => 0;
    public override string Name => "Photon";

    public override void Start()
    {
        Instance = this;
        Cfg = Config;
        if (Cfg.Tracing.Enabled)
            PhotonTrace.Configure(Cfg.Tracing.FilePath);
        ServerManager.Start();
    }

    public override void Stop()
    {
        ServerManager.Stop();
    }
}
