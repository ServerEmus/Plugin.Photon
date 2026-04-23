using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;

namespace Plugin.Photon.Operations;

public class CreateGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.CreateGame;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        CreateGameParameters createGameParameters = new(request.Parameters);
        GameResponseParameters responseParameters = new();

        string roomName = createGameParameters.RoomName ?? createGameParameters.GameId ?? client.RoomName ?? Guid.NewGuid().ToString();

        if (client.ServerConnection != ServerConnection.MasterServer && RoomManager.IsRoomExist(roomName))
        {
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = ErrorCode.GameIdAlreadyExists,
                DebugMessage = $"Room ({roomName}) already exist!"
            };
        }

        client.RoomName = roomName;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            responseParameters.GameServerAddress = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";
            responseParameters.RoomName = roomName;
            var parametersOut = responseParameters.GetParameter();
            if (!string.IsNullOrEmpty(client.AuthToken))
                parametersOut[ParameterCode.Token] = client.AuthToken;
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = 0,
                Parameters = parametersOut
            };
        }

        createGameParameters.RoomName = roomName;
        RoomManager.CreteGameRoom(client, createGameParameters, out int currentActor, out Room room);
        room.ActorsProperties[currentActor].Merge(createGameParameters.PlayerProperties ?? []);

        responseParameters.LocalActorNumber = currentActor;
        responseParameters.GameProperties = RoomManager.BuildJoinGameProperties(room, true);
        responseParameters.RoomOption = room.RoomOption;
        responseParameters.RoomOptionSet = true;
        responseParameters.ActorList = [.. room.ActorsProperties.Keys];
        responseParameters.PlayerProperties = room.WriteActorProperties(currentActor);
        if (responseParameters.PlayerProperties.Count == 0)
            responseParameters.PlayerProperties = null;

        client.PostResponseActions.Add(static c =>
        {
            RoomManager.SendJoin(c);
            RoomManager.ReceiveRoomCache(c);
        });

        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
