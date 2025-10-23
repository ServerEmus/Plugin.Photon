using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class GetRegionsResponseParameters
{
    public List<string> Regions = [];
    public List<string> Servers = [];

    public ParameterDictionary GetParameter()
    {
        return new()
        {
            { ParameterCode.Region, Regions.ToArray() },
            { ParameterCode.Address, Servers.ToArray() }
        };
    }
}
