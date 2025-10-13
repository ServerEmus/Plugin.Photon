using Plugin.Photon.Enums;

namespace Plugin.Photon.Datas;

public class OperationResponse 
{
    public OperationCode OperationCode;
    public short ReturnCode;
    public string? DebugMessage;
    public ParameterDictionary Parameters = [];

    public override string ToString()
    {
        return $"(OperationResponse) Code: {OperationCode} ReturnCode: {ReturnCode} DebugMessage: {DebugMessage} DataCount : {Parameters.Count} {string.Join(", ", Parameters.Keys)}";
    }
}
