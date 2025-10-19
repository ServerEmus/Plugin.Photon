using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.PhotonRelated.StructWrapping;
using Plugin.Photon.Ports;

namespace Plugin.Photon.Operations;

internal class JoinRandomGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinRandomGame;

    public OperationResponse? Process(ClientData client, OperationRequest request)
    {
        JoinRandomGameParameters parameters = new(request.Parameters);

        string GameId = (string)request.Parameters[(byte)ParameterCodesEnum.GameId_JoinGameRequest]!;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.GameServer);
            string endpoint = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";

            // Master server just return this, we dont really need to do anything with it tbh.
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = 0,
                Parameters = new()
                {
                    { ParameterCode.Address, endpoint },
                    { ParameterCode.RoomName, GameId },
                }
            };
        }

        // ActorNr / ActorList / PluginName / PlayerProperties / GameProperties / RoomOptionFlags


        // GameEnteredOnGameServer

        return null;
    }
}
