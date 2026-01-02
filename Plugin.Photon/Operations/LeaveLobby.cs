using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;

namespace Plugin.Photon.Operations;

public class LeaveLobby : IOperationProcessor
{
    public OperationCode OperationCode =>  OperationCode.LeaveLobby;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        RoomManager.LeaveRoom(client);

        return new()
        { 
            OperationCode = OperationCode,
            ReturnCode = 0,
        };
    }
}
