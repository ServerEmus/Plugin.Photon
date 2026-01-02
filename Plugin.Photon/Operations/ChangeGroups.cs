using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;

namespace Plugin.Photon.Operations;

public class ChangeGroups : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.ChangeGroups;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        var room = RoomManager.GetRoom(client.RoomName!);
        ChangeGroupsParameter changeGroupsParameter = new(request.Parameters);
        room.ChangeGroup(client, changeGroupsParameter.GroupsToRemove, changeGroupsParameter.GroupsToAdd);
        return null;
    }
}
