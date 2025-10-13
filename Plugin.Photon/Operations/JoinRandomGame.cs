using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.Operations;

internal class JoinRandomGame : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.JoinRandomGame;

    public OperationResponse? Process(ClientData client, OperationRequest request)
    {
        string GameId = (string)request.Parameters[(byte)ParameterCodesEnum.GameId_JoinGameRequest]!;
        if (client.ServerConnection == ServerConnection.MasterServer)
        {
            // Master server just return this, we dont really need to do anything with it tbh.
            return new()
            {
                OperationCode = OperationCode,
                ReturnCode = 0,
                Parameters = new()
                {
                    { (byte)ParameterCodesEnum.Address_JoinGameResponse, "127.0.0.1:5056" },
                    { (byte)ParameterCodesEnum.AuthenticationToken_JoinGameResponse, $"TokenForGameId_{GameId}" },
                    { (byte)ParameterCodesEnum.GameId_JoinGameRequest, GameId },
                }
            };
        }

        return null;
    }
}
