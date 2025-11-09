using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class AuthenticateResponseParameters
{
    public string? UserId;
    public string? Nickname;
    public object? Token;
    public Dictionary<byte, object>? EncryptionData = null;

    // Only nameserver!
    public string? Cluster;
    public string? Address;

    // only masterserver
    public int? Position;

    public Dictionary<byte, object>? CustomAuthenticationResponse = null;

    public ParameterDictionary GetParameter()
    {
        ParameterDictionary parameters = [];

        if (Token != null)
            parameters.Add(ParameterCode.Token, Token);

        if (!string.IsNullOrEmpty(UserId))
            parameters.Add(ParameterCode.UserId, UserId);

        if (!string.IsNullOrEmpty(Nickname))
            parameters.Add(ParameterCode.NickName, Nickname);

        if (EncryptionData != null)
            parameters.Add(ParameterCode.EncryptionData, EncryptionData);

        if (!string.IsNullOrEmpty(Cluster))
            parameters.Add(ParameterCode.Cluster, Cluster);

        if (!string.IsNullOrEmpty(Address))
            parameters.Add(ParameterCode.Address, Address);

        if (CustomAuthenticationResponse != null)
            parameters.Add(ParameterCode.Data, CustomAuthenticationResponse);

        if (Position.HasValue)
            parameters.Add(ParameterCode.Position, Position.Value);

        return parameters;
    }
}
