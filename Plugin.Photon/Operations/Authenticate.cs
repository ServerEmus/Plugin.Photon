using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;
using Serilog;

namespace Plugin.Photon.Operations;

public class Authenticate : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.Authenticate;

    public OperationResponse? Process(ClientData client, OperationRequest request)
    {
        AuthenticateParameters parameters = new(request.Parameters);
        OperationResponse response = new()
        {
            OperationCode = request.OperationCode,
            ReturnCode = 0,
        };
        string UserId = parameters.UserId ?? Guid.NewGuid().ToString();
        switch (client.ServerConnection)
        {
            case ServerConnection.MasterServer:
                {
                    // UserId, Nickname, Encryption can be set here.

                    if (parameters.Token == null)
                        Log.Error("Master server does not have token!");
                    response.Parameters = new()
                    {
                        { ParameterCode.Position, 0 },
                        { ParameterCode.Token, parameters.Token! },
                    };
                }
                break;
            case ServerConnection.NameServer:
                {
                    // UserId, Nickname, Encryption can be set here.

                    // Only nameserver sets Cluster, Address,

                    ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.MasterServer);
                    string endpoint = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";
                    response.Parameters = new()
                    {
                        { ParameterCode.Cluster, "default"},
                        { ParameterCode.Address, endpoint },
                        { ParameterCode.Token, $"{parameters.AppId}_{UserId}" },
                        { ParameterCode.UserId, UserId },
                    };
                }
                break;
            default:
                break;
        }

        // Any can return the "Data". Used for OnCustomAuthenticationResponse on client.
        // We can also set token whenever we like but its good for when we actually starting.

        return response;
    }
}
