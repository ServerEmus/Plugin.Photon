using Plugin.Photon.Datas;
using Plugin.Photon.Enums;
using Plugin.Photon.Managers;
using Plugin.Photon.OperationParameters;
using Serilog;

namespace Plugin.Photon.Operations;

public class SetProperties : IOperationProcessor
{
    public OperationCode OperationCode => OperationCode.SetProperties;

    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command)
    {
        SetPropertiesParameters propertiesParameters = new(request.Parameters);
        if (propertiesParameters.ExpectedProperties != null)
            Log.Information("Expected values exists! {exp}", propertiesParameters.ExpectedProperties);

        RoomManager.SetProperties(client, propertiesParameters);

        return new()
        {
            OperationCode = OperationCode,
            ReturnCode = 0,
        }; ;
    }
}
