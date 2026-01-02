using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.OperationParameters;
using Plugin.Photon.Ports;

namespace Plugin.Photon.Operations;

internal class GetRegionList : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.GetRegionList;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.MasterServer);
        GetRegionsResponseParameters responseParameters = new()
        {
            Regions = ["eu"],
            Servers = [$"{PhotonPlugin.Cfg.ExternalAddress}:{gameServerPort}"]
        };
        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = responseParameters.GetParameter()
        };
    }
}
