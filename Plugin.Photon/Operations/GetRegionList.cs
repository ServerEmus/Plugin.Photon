using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Ports;

namespace Plugin.Photon.Operations;

internal class GetRegionList : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.GetRegionList;

    public OperationResponse? Process(ClientData client, OperationRequest request)
    {
        string[] region = ["eu"];

        ushort gameServerPort = ConnectionPorts.Get(client.ConnectionProtocol, ServerConnection.MasterServer, false);

        string endpoint = $"{PhotonPlugin.Instance.Config.ExternalAddress}:{gameServerPort}";

        string[] endpoints = [endpoint];
        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = new()
            {
                { (byte)ParameterCodesEnum.Region_GetRegionListResponse, region },
                { (byte)ParameterCodesEnum.Endpoints_GetRegionListResponse, endpoints },
            },
            DebugMessage = null,
        };
    }
}
