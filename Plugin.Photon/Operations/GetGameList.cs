using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;

namespace Plugin.Photon.Operations;

internal class GetGameList : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.GetGameList;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        return new()
        {
            OperationCode = OperationCode,
            Parameters =
            {
                { ParameterCode.GameList, RoomManager.GetRoomList(client.ClientAppId) }
            },
            ReturnCode = 0,
        };
    }
}
