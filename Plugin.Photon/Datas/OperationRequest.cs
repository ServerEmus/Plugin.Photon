using Plugin.Photon.Enums;

namespace Plugin.Photon.Datas;

public class OperationRequest
{
    public OperationCode OperationCode;
    public ParameterDictionary Parameters = [];

    public override string ToString()
    {
        return $"(OperationRequest) OperationCode: {OperationCode} Count: {Parameters.Count} {string.Join(", ", Parameters.Keys)}";
    }
}
