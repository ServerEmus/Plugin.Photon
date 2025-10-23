using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;
using Serilog;

namespace Plugin.Photon.Operations;

internal class JoinRandomGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinRandomGame;

    public OperationResponse? Process(ClientData client, OperationRequest request)
    {
        JoinRandomGameParameters parameters = new(request.Parameters);
        GameResponseParameters responseParameters = new();
        string? RoomName = parameters.RoomName;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            responseParameters.GameServerAddress = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";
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

        var room = RoomManager.GetRoom(RoomName);
        if (room.RoomOption != parameters.RoomOption && parameters.RoomOption != RoomOption.None)
            room.RoomOption = parameters.RoomOption;

        int currentActor = room.ActorsProperties.Count + 1;
        room.ActorsProperties[currentActor] = parameters.PlayerProperties ?? [];
        room.ReadFromProperties(parameters.GameProperties);


        responseParameters.GameProperties = room.WriteAllProperties();
        responseParameters.RoomOption = room.RoomOption;
        responseParameters.ActorList = room.ActorsProperties.Keys.ToArray();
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
