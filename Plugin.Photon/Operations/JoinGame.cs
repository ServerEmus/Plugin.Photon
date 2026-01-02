using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;
using Serilog;

namespace Plugin.Photon.Operations;

public class JoinGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinGame;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        JoinGameParameters parameters = new(request.Parameters);
        GameResponseParameters responseParameters = new();
        string? RoomName = parameters.RoomName;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            responseParameters.GameServerAddress = $"{PhotonPlugin.Cfg.ExternalAddress}:{gameServerPort}";
            responseParameters.RoomName = RoomName;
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
        /*
        string newRoom = RoomManager.GetRoomIdWithSameGameProps(parameters.RoomName!, parameters);
        parameters.LobbyName = newRoom;
        */
        if (parameters.JoinMode == JoinMode.CreateIfNotExists && !RoomManager.IsRoomExist(RoomName))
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

        if (room.RoomOption != parameters.RoomOptionFlags && parameters.RoomOptionFlags != RoomOption.None)
            room.RoomOption = parameters.RoomOptionFlags;

        room.ActorsProperties[currentActor].Merge(parameters.PlayerProperties ?? []);

        responseParameters.LocalActorNumber = currentActor;
        responseParameters.GameProperties = room.WriteAllProperties(true);
        responseParameters.RoomOption = room.RoomOption;
        responseParameters.RoomOptionSet = true;
        responseParameters.ActorList = [.. room.ActorsProperties.Keys];
        responseParameters.PlayerProperties = room.WriteActorProperties(currentActor);
        if (responseParameters.PlayerProperties.Count == 0)
            responseParameters.PlayerProperties = null;
        // ActorNr / ActorList / PluginName / PlayerProperties / GameProperties / RoomOptionFlags


        RoomManager.SendJoin(client);

        RoomManager.ReceiveRoomCache(client);

        // GameEnteredOnGameServer

        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
