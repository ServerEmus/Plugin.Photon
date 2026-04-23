using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;

namespace Plugin.Photon.Operations;

public class Authenticate : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.Authenticate;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        AuthenticateParameters parameters = new(request.Parameters);
        AuthenticateResponseParameters responseParameters = new();
        string userId = parameters.UserId ?? Guid.NewGuid().ToString();

        client.UserId = userId;

        static string BuildToken(string appId, string userId)
            => $"{appId}_{userId}_{Guid.NewGuid():N}";

        switch (client.ServerConnection)
        {
            case ServerConnection.MasterServer:
                client.AuthToken = parameters.Token?.ToString() ?? client.AuthToken ?? BuildToken(parameters.AppId ?? client.ClientAppId, userId);
                responseParameters.Position = 0;
                responseParameters.Token = client.AuthToken;
                responseParameters.UserId = userId;
                break;
            case ServerConnection.NameServer:
                {
                    ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.MasterServer);
                    client.AuthToken = client.AuthToken ?? BuildToken(parameters.AppId ?? client.ClientAppId, userId);
                    responseParameters.Cluster = "default";
                    responseParameters.Address = $"{PhotonPlugin.Cfg.ExternalAddress}:{gameServerPort}";
                    responseParameters.Token = client.AuthToken;
                    responseParameters.UserId = userId;
                }
                break;
            default:
                if (parameters.Token != null)
                    client.AuthToken = parameters.Token.ToString();
                break;
        }

        return new()
        {
            OperationCode = request.OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
