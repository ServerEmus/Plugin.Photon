using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Serilog;

namespace Plugin.Photon.Operations;

public class ExchangeKeys : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.ExchangeKeys;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        var data = (byte[])request.Parameters[1]!;
        if (data == null || data.Length == 0)
        {
            Log.Error("Establishing encryption keys failed. Server's public key is null or empty");
            return new() { OperationCode = OperationCode, ReturnCode = -1, DebugMessage = "Encryption key is not present or invalid" };
        }

        byte[] responseKey = EncryptionManager.ExchangeKeys(client.Challenge, data);
        OperationResponse response = new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
            Parameters = new()
            {
                { 1, responseKey },
            },
            DebugMessage = null,
        };
        if (responseKey == null)
        {
            response.ReturnCode = -1;
        }
        return response;
    }
}
