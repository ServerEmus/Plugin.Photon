using Plugin.Photon.Enums;
using Plugin.Photon.Protocols;

namespace Plugin.Photon.Datas;

public class ClientData
{
    public short PeerId;
    public int Challenge;

    public ConnectionProtocol ConnectionProtocol;
    public ServerConnection ServerConnection;

    public string? UserId;
    public CoreProtocol CoreProtocol = Protocol.ProtocolDefault;
    public byte[] ClientVersion = [];
    public string ClientAppId = string.Empty;
    public byte ClientSdkId;

    public string? RoomName;
    public int RoomActorId;
}
