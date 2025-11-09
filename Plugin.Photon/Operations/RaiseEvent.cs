using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Serilog;

namespace Plugin.Photon.Operations;

public class RaiseEvent : IOperationProcessor
{
    public OperationCode OperationCode =>  OperationCode.RaiseEvent;

    public OperationResponse? Process(ClientData client, OperationRequest request, bool isUnreliable)
    {
        RaiseEventParameters eventParameters = new(request.Parameters);
        string room = client.RoomName!;
        EventData eventData = new()
        {
            Code = eventParameters.EventCode,
            CustomData = eventParameters.Data
        };
        if (eventParameters.CachingOption > 0)
        {
            //Log.Warning("Caching hasnt been implemented yet!");
            RoomManager.EventRoomCahcing(client, eventData, (EventCaching)eventParameters.CachingOption);
        }
        List<ClientData> peers = RoomManager.GetPeersFromRoom(room);
        if (eventParameters.ActorList != null)
        {
            peers = RoomManager.GetPeersFromActorList(room, eventParameters.ActorList);
        }
        if (request.Parameters.ContainsKey(ParameterCode.Group))
        {
            peers = RoomManager.GetPeersFromInterestGroup(room, eventParameters.InterestGroup);
        }
        if (request.Parameters.ContainsKey(ParameterCode.ReceiverGroup))
        {
            peers = RoomManager.GetPeersFromReceiveGroup(room, eventParameters.ReceiverGroup, client);
        }
        RoomManager.SendEventWithRoom(client, eventData, peers, isUnreliable);
        return null;
    }
}
