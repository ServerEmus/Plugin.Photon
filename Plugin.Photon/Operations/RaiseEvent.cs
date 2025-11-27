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
        Room room = RoomManager.GetRoom(client);
        Log.Information("Raising event in room: {roomname}", room.Name);
        EventData eventData = new()
        {
            Code = eventParameters.EventCode,
            CustomData = eventParameters.Data
        };
        if (eventParameters.CachingOption > 0)
        {
            //Log.Warning("Caching hasnt been implemented yet!");
            RoomManager.EventRoomCahcing(client, eventData, (EventCaching)eventParameters.CachingOption);
            return null;
        }
        List<ClientData> peers = room.Clients.Where(x => x != client).ToList();
        if (eventParameters.ActorList != null)
        {
            peers = room.GetPeersFromActorList(eventParameters.ActorList);
        }
        if (request.Parameters.ContainsKey(ParameterCode.Group))
        {
            peers = room.GetPeersFromInterestGroup(eventParameters.InterestGroup);
        }
        if (request.Parameters.ContainsKey(ParameterCode.ReceiverGroup))
        {
            peers = room.GetPeersFromReceiveGroup(eventParameters.ReceiverGroup, client);
        }
        RoomManager.SendEventWithRoom(client, eventData, peers, isUnreliable);
        return null;
    }
}
