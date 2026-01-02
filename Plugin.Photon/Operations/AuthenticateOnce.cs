using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;
using Serilog;

namespace Plugin.Photon.Operations;

public class AuthenticateOnce : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.AuthenticateOnce;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        Log.Warning("AuthenticateOnce IS NOT COMPLETE!");

        AuthenticateOnceParameters parameters = new(request.Parameters);
        AuthenticateResponseParameters responseParameters = new();
        string UserId = parameters.UserId ?? Guid.NewGuid().ToString();
        switch (client.ServerConnection)
        {
            case ServerConnection.MasterServer:
                {
                    // UserId, Nickname, Encryption can be set here.

                    if (parameters.Token == null)
                        Log.Error("Master server does not have token!");

                    responseParameters.Position = 0;
                    responseParameters.Token = parameters.Token!;
                }
                break;
            case ServerConnection.NameServer:
                {
                    // UserId, Nickname, Encryption can be set here.

                    // Only nameserver sets Cluster, Address,

                    ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.MasterServer);

                    responseParameters.Cluster = "default";
                    responseParameters.Address = $"{PhotonPlugin.Cfg.ExternalAddress}:{gameServerPort}";
                    responseParameters.Token = $"{parameters.AppId}_{UserId}";
                    responseParameters.UserId = UserId;
                }
                break;
            default:
                break;
        }

        // Any can return the "Data". Used for OnCustomAuthenticationResponse on client.
        // We can also set token whenever we like but its good for when we actually starting.

        return new()
        {
            OperationCode = request.OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
