using Plugin.Photon.Managers;
using ServerShared.Interfaces;

namespace Plugin.Photon;

internal class PhotonPlugin : IPlugin
{
    public uint Priority => 0;

    public string Name => "Photon";

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }

    public void Initialize()
    {
        ServerManager.Start();
    }

    public void ShutDown()
    {
        ServerManager.Stop();
    }
}
