using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.Operations;

public interface IOperationProcessor
{
    public OperationCode OperationCode { get; }
    public OperationResponse? Process(ClientData client, OperationRequest request, CommandType command);
}
