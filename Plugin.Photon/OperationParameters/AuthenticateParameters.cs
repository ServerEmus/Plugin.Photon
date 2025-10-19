using Plugin.Photon.Datas;
using Plugin.Photon.Enums;

namespace Plugin.Photon.OperationParameters;

public class AuthenticateParameters(ParameterDictionary kv)
{
    // Values.
    public bool EnableLobbyStats = kv.TryGetObject<bool>(ParameterCode.LobbyStats);
    public object? Token = kv.TryGetObject(ParameterCode.Token);

    public string? AppVersion = kv.TryGetObject<string>(ParameterCode.AppVersion);
    public string? AppId = kv.TryGetObject<string>(ParameterCode.ApplicationId);
    public string? Region = kv.TryGetObject<string>(ParameterCode.Region);

    public string? UserId = kv.TryGetObject<string>(ParameterCode.UserId);

    public CustomAuthenticationType AuthType = kv.TryGetObject<CustomAuthenticationType>(ParameterCode.ClientAuthenticationType);
    public string? AuthParameters = kv.TryGetObject<string>(ParameterCode.ClientAuthenticationParams);
    public object? AuthData = kv.TryGetObject(ParameterCode.ClientAuthenticationData);
}
