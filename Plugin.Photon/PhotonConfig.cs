namespace Plugin.Photon;

internal class PhotonConfig
{
    public string ExternalAddress { get; set; } = "192.168.1.50";

    public bool DisableOldPorts { get; set; }

    public PhotonDebugs Debugs { get; set; } = new();

    public class PhotonDebugs
    {
        public bool ShowNew { get; set; }
        public bool ShowHeader { get; set; }
        public bool ShowCommand { get; set; }
        public bool ShowMessage { get; set; }
    }
}
