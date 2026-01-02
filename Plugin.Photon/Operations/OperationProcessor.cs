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
        new AuthenticateOnce(),

        new CreateGame(),
        new JoinGame(),
        new JoinRandomGame(),

        new JoinLobby(),
        new LeaveLobby(),

        new SetProperties(),
        new RaiseEvent(),
        new ChangeGroups(),

        new GetGameList(),
    ];

    public static OperationResponse? ProcessCode(OperationCode operationCode, ClientData client, OperationRequest request, CommandType commandType)
    {
        foreach (var processor in Processors)
        {
            if (processor.OperationCode != operationCode)
                continue;
            Log.Debug("Processing with parameters: {data} | {isUnreliable}", request.Parameters.paramDict, commandType);
            var response = processor.Process(client, request, commandType);
            if (response != null)
                Log.Debug("Response: {RSP}", response.Parameters.paramDict);
            return response;
        }
        return null;
    }
}
