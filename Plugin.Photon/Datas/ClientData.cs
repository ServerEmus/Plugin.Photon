using Plugin.Photon.Enums;
using Plugin.Photon.Protocols;
using Serilog;

namespace Plugin.Photon.Datas;

public class ClientData
{
    public short PeerId;
    public int Challenge;

    public ConnectionProtocol ConnectionProtocol;
    public ServerConnection ServerConnection;

    public string? UserId;
    public string? AuthToken;
    public CoreProtocol CoreProtocol = Protocol.ProtocolDefault;
    public byte[] ClientVersion = [];
    public string ClientAppId = string.Empty;
    public byte ClientSdkId;

    public string? RoomName;
    public List<Action<ClientData>> PostResponseActions = [];

    public int RoomActorId
    {
        get;
        set
        {
            Log.Information("Room Actor ID changed from {Field} to {Value}", field, value);
            field = value;
        }
    }
}
