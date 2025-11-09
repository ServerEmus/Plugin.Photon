using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Serilog;

namespace Plugin.Photon.Operations;

public static class OperationProcessor
{
    public static List<IOperationProcessor> Processors { get; } =
    [
        new ExchangeKeys(),
        new GetRegionList(),
        new Authenticate(),
        new JoinRandomGame(),
        new SetProperties(),
        new RaiseEvent(),
        new ChangeGroups(),
        new JoinGame(),
    ];

    public static OperationResponse? ProcessCode(OperationCode operationCode, ClientData client, OperationRequest request, bool isUnreliable)
    {
        foreach (var processor in Processors)
        {
            if (processor.OperationCode != operationCode)
                continue;
            Log.Debug("Processing with parameters: {data} | {isUnreliable}", request.Parameters.paramDict, isUnreliable);
            var response = processor.Process(client, request, isUnreliable);
            if (response != null)
                Log.Debug("Response: {RSP}", response.Parameters.paramDict);
            return response;
        }
        return null;
    }
}
