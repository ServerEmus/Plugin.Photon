using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;

namespace Plugin.Photon.Operations;

public class JoinLobby : IOperationProcessor
{
    public OperationCode OperationCode =>  OperationCode.JoinLobby;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        JoinLobbyParameters lobbyParameters = new(request.Parameters);
        if (string.IsNullOrEmpty(lobbyParameters.LobbyName)) // Empty room is our default room
        {
            RoomManager.ConnectDefaultRoom(client);

            RoomManager.SendEventAsMasterOnDefault(client, new()
            { 
                Code = EventCode.GameList,
                Parameters =
                {
                    { ParameterCode.GameList, RoomManager.GetRoomList() }
                }
            }, [client]);
        }
        else
        {
            Room room = RoomManager.GetRoom(lobbyParameters.LobbyName);
            RoomManager.JoinRoom(room, client, out _);
        }

        return new()
        { 
            OperationCode = OperationCode,
            ReturnCode = 0,
        };
    }
}
