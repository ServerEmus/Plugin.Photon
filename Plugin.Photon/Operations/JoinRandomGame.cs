using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;
using Serilog;

namespace Plugin.Photon.Operations;

internal class JoinRandomGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinRandomGame;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        JoinRandomGameParameters parameters = new(request.Parameters);
        GameResponseParameters responseParameters = new();
        string? RoomName = parameters.RoomName;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            responseParameters.GameServerAddress = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";
            responseParameters.RoomName = RoomManager.GetNextNewRoom(RoomName!);
            // Master server just return this, we dont really need to do anything with it tbh.
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = 0,
                Parameters = responseParameters.GetParameter()
            };
        }
        if (string.IsNullOrEmpty(RoomName))
        {
            Log.Error("Room name is empty!!");
            return null;
        }

        int currentActor;
        Room room;
        int errorCode = 0;

        if (parameters.JoinMode == JoinMode.CreateIfNotExists && !RoomManager.IsRoomExist(parameters.RoomName!))
            RoomManager.CreteGameRoom(client, parameters, out currentActor, out room);
        else
            errorCode = RoomManager.JoinGameRoom(client, parameters, out currentActor, out room);

        if (errorCode != ErrorCode.Ok)
        {
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = (short)errorCode,
            };
        }

        room.ActorsProperties[currentActor].Merge(parameters.PlayerProperties ?? []);

        responseParameters.LocalActorNumber = currentActor;
        responseParameters.GameProperties = RoomManager.BuildJoinGameProperties(room, true);
        responseParameters.RoomOption = room.RoomOption;
        responseParameters.RoomOptionSet = true;
        responseParameters.ActorList = [.. room.ActorsProperties.Keys];
        responseParameters.PlayerProperties = room.WriteActorProperties(currentActor);
        if (responseParameters.PlayerProperties.Count == 0)
            responseParameters.PlayerProperties = null;
        // ActorNr / ActorList / PluginName / PlayerProperties / GameProperties / RoomOptionFlags

        // GameEnteredOnGameServer

        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
