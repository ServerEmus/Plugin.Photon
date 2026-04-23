using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Serilog;

namespace Plugin.Photon.Operations;

public class RaiseEvent : IOperationProcessor
{
    public OperationCode OperationCode =>  OperationCode.RaiseEvent;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        RaiseEventParameters eventParameters = new(request.Parameters);
        Room room = RoomManager.GetRoom(client);
        Log.Information("Raising event in room: {roomname}", room.Name);

        object? eventDataPayload = eventParameters.Data;
        if (eventParameters.EventCode == 200 && eventDataPayload is System.Collections.Hashtable hashtable && hashtable.ContainsKey((byte)6))
        {
            hashtable[(byte)6] = Environment.TickCount;
        }

        EventData eventData = new()
        {
            Code = eventParameters.EventCode,
            Sender = client.RoomActorId,
            CustomData = eventDataPayload
        };

        if (eventParameters.CachingOption > 0)
        {
            RoomManager.EventRoomCahcing(client, eventData, (EventCaching)eventParameters.CachingOption);
        }
        else
        {
            RoomManager.TryAutoCacheStartupEvent(client, eventData);
        }

        // REPO appears to expect its raised events to be echoed back through the room even in a solo lobby.
        // So the safe default here is ALL room peers unless the request explicitly narrows recipients.
        List<ClientData> peers = [.. room.Clients];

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

        // PUN/REPO instantiation + sync events should not be echoed back to the sender.
        // The local client already instantiated/serialized them locally, and echoing them
        // back causes duplicate PhotonView registration (1001/2001/etc.) and broken state.
        if (eventParameters.EventCode is 200 or 201 or 202 or 206 or 212 or 203)
            peers = peers.Where(p => p != client).ToList();

        RoomManager.SendEventWithRoom(client, eventData, peers, command);
        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
        };
    }
}
