using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Ports;
using Serilog;

namespace Plugin.Photon.Operations;

internal class Authenticate : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.Authenticate;

    public OperationResponse? Process(ClientData client, OperationRequest request)
    {
        if (request.Parameters.TryGetValue((byte)ParameterCodesEnum.ApplicationVersion_AuthenticateRequest, out object? value))
        {
            var Version = (string)value!;
            string UserId = string.Empty;

            if (request.Parameters.TryGetValue((byte)ParameterCodesEnum.UserId_AuthenticateRequest, out var o_UserId) && o_UserId != null)
                UserId = (string)o_UserId;
            if (string.IsNullOrEmpty(UserId))
                UserId = Guid.NewGuid().ToString();
            request.Parameters.TryGetValue((byte)ParameterCodesEnum.ApplicationId_AuthenticateRequest, out var AppId);
            request.Parameters.TryGetValue((byte)ParameterCodesEnum.Region_AuthenticateRequest, out var Region);
            request.Parameters.TryGetValue((byte)ParameterCodesEnum.ClientAuthenticationType_AuthenticateRequest, out var AuthType);
            request.Parameters.TryGetValue((byte)ParameterCodesEnum.ClientAuthenticationParams_AuthenticateRequest, out var AuthParams);
            Log.Information("Authenticate! Version {Version} AppId {AppId} Region {Region}, UserId {UserId} AuthType {AuthType} Params {AuthParams}", Version, AppId, Region, UserId, AuthType, AuthParams);
            client.UserId = UserId;
            if (string.IsNullOrEmpty(Version))
            {
                return new()
                {
                    OperationCode = request.OperationCode,
                    ReturnCode = 0,
                    Parameters = new()
                    {
                        { (byte)ParameterCodesEnum.QueuePosition_AuthenticateResponse, 0 },
                        { (byte)ParameterCodesEnum.AuthenticationToken_AuthenticateResponse, $"{AppId}_{UserId}" },
                    },
                    DebugMessage = null,
                };
            }

            ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.MasterServer, false);
            string endpoint = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";

            return new()
            {
                OperationCode = request.OperationCode,
                ReturnCode = 0,
                Parameters = new()
                {
                    { (byte)ParameterCodesEnum.CurrentCluster_AuthenticateResponse, "default"},
                    { (byte)ParameterCodesEnum.MasterEndpoint_AuthenticateResponse, endpoint },
                    { (byte)ParameterCodesEnum.AuthenticationToken_AuthenticateResponse, $"{AppId}_{UserId}" },
                    { (byte)ParameterCodesEnum.UserId_AuthenticateResponse, UserId },
                },
                DebugMessage = null,
            };
        }

        var token = request.Parameters[(byte)ParameterCodesEnum.Token_AuthenticateRequest];

        if (client.ServerConnection == ServerConnection.GameServer)
        {
            return new()
            {
                OperationCode = request.OperationCode,
                ReturnCode = 0,
            };
        }
        return new()
        {
            OperationCode = request.OperationCode,
            ReturnCode = 0,
            Parameters = new()
            {
                { (byte)ParameterCodesEnum.QueuePosition_AuthenticateResponse, 0 },
                { (byte)ParameterCodesEnum.AuthenticationToken_AuthenticateResponse, token },
            },
            DebugMessage = null,
        };
    }
}
