using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Extensions;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;

namespace Plugin.Photon.Operations;

internal class CreateGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.CreateGame;
    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        CreateGameParameters createGameParameters = new(request.Parameters);
        GameResponseParameters responseParameters = new();

        if (RoomManager.IsRoomExist(createGameParameters.RoomName!))
        {
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = ErrorCode.GameIdAlreadyExists,
                DebugMessage = $"Room ({createGameParameters.RoomName}) already exist!"
            };
        }

        string RoomName = createGameParameters.RoomName!;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            responseParameters.GameServerAddress = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";
            responseParameters.RoomName = RoomManager.GetNextNewRoom(RoomName);
            // Master server just return this, we dont really need to do anything with it tbh.
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = 0,
                Parameters = responseParameters.GetParameter()
            };
        }

        RoomManager.CreteGameRoom(client, createGameParameters, out int currentActor, out Room room);

        room.ActorsProperties[currentActor].Merge(createGameParameters.PlayerProperties ?? []);

        responseParameters.LocalActorNumber = currentActor;
        responseParameters.GameProperties = room.WriteAllProperties();
        responseParameters.RoomOption = room.RoomOption;
        responseParameters.RoomOptionSet = true;
        responseParameters.ActorList = [.. room.ActorsProperties.Keys];
        responseParameters.PlayerProperties = room.WriteActorProperties(currentActor);
        if (responseParameters.PlayerProperties.Count == 0)
            responseParameters.PlayerProperties = null;


        return new()
        { 
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
