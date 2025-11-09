namespace Plugin.Photon.Enums;

public enum MessageType : byte
{
    Init,
    InitResponse,
    OperationRequest,
    OperationResponse,
    Event,
    DisconnectMessage,
    InternalOperationRequest,
    InternalOperationResponse,
    Message,
    RawMessage,
    Unknown = 255
}
