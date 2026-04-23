using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;
using Plugin.Photon.Enums;

namespace Plugin.Photon.Operations;

public class JoinGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinGame;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        JoinGameParameters parameters = new(request.Parameters);
        GameResponseParameters responseParameters = new();
        string? roomName = parameters.RoomName ?? parameters.GameId ?? client.RoomName;

        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            responseParameters.GameServerAddress = $"{PhotonPlugin.Cfg.ExternalAddress}:{gameServerPort}";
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

        if (string.IsNullOrEmpty(roomName))
        {
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = ErrorCode.GameDoesNotExist,
                DebugMessage = "Room name is empty"
            };
        }

        int errorCode = ErrorCode.Ok;
        parameters.RoomName = roomName;

        int currentActor;
        Room room;
        if (parameters.JoinMode == JoinMode.CreateIfNotExists && !RoomManager.IsRoomExist(roomName))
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

        if (room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase))
        {
            room.EmptyRoomTimeToLive = 0;
            room.PlayerTimeToLive = 2000;
            room.CustomProperties[GamePropertyKey.EmptyRoomTtl] = 0;
            room.CustomProperties[GamePropertyKey.PlayerTtl] = 2000;
        }

        responseParameters.LocalActorNumber = currentActor;
        responseParameters.GameProperties = RoomManager.BuildJoinGameProperties(room, true);
        responseParameters.RoomOption = room.RoomOption;
        responseParameters.RoomOptionSet = true;
        responseParameters.ActorList = [.. room.ActorsProperties.Keys];
        responseParameters.PlayerProperties = room.WriteActorProperties(currentActor);
        if (!room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase))
        {
            responseParameters.PluginName = "CleanPlugin";
            responseParameters.PluginVersion = "1.0";
        }
        if (responseParameters.PlayerProperties.Count == 0)
            responseParameters.PlayerProperties = null;

        if (room.Name.EndsWith("_voice_", StringComparison.OrdinalIgnoreCase))
        {
            room.CustomProperties[Plugin.Photon.Enums.GamePropertyKey.MaxPlayersInt] = 20;
            room.CustomProperties[Plugin.Photon.Enums.GamePropertyKey.MaxPlayers] = (byte)20;
            room.CustomProperties[Plugin.Photon.Enums.GamePropertyKey.IsOpen] = true;
            room.CustomProperties[Plugin.Photon.Enums.GamePropertyKey.IsVisible] = false;
            room.CustomProperties[Plugin.Photon.Enums.GamePropertyKey.PlayerCount] = room.PlayerCount;
            room.CustomProperties[Plugin.Photon.Enums.GamePropertyKey.CleanupCacheOnLeave] = true;
        }

        client.PostResponseActions.Add(static c =>
        {
            RoomManager.SendJoin(c);
            RoomManager.SendExistingStateToPeer(c);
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
