namespace Plugin.Photon.Datas;

public class OperationResponse 
{
    public byte OperationCode;
    public short ReturnCode;
    public string? DebugMessage;
    public Dictionary<byte, object?> Parameters = [];

    public override string ToString()
    {
        return $"(OperationResponse) Code: {OperationCode} ({(OperationCodeEnum)OperationCode}) ReturnCode: {ReturnCode} DebugMessage: {DebugMessage} DataCount : {Parameters.Count} {string.Join(", ", Parameters.Keys)}";
    }
}
