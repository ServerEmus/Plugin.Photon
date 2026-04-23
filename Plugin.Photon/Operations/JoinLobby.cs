using System.Threading.Tasks;
using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;

namespace Plugin.Photon.Operations;

public class JoinLobby : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinLobby;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        JoinLobbyParameters lobbyParameters = new(request.Parameters);
        var lobbyName = lobbyParameters.LobbyName ?? string.Empty;

        RoomManager.ConnectDefaultRoom(client, lobbyName);

        client.PostResponseActions.Add(static c =>
        {
            _ = Task.Run(async () =>
            {
                await Task.Delay(10).ConfigureAwait(false);
                EventData evt = new()
                {
                    Code = EventCode.GameList,
                    Parameters =
                    {
                        { ParameterCode.GameList, RoomManager.GetRoomList(c.ClientAppId) }
                    }
                };
                EventManager.SendEvent(evt, c);
            });
        });

        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
        };
    }
}
