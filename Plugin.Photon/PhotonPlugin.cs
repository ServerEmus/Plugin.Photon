using Plugin.Photon.Managers;
using ServerShared.Plugins;

namespace Plugin.Photon;

internal class PhotonPlugin : Plugin<PhotonConfig>
{
    public static PhotonPlugin? Instance;
    public override uint Priority => 0;
    public override string Name => "Photon";

    public override void Start()
    {
        Instance = this;
        ServerManager.Start();
    }
    public override void Stop()
    {
        Instance = null;
        ServerManager.Stop();
    }
}
