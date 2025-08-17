using Plugin.Photon.Datas;
using Serilog;

namespace Plugin.Photon.Managers;

public static class MessageManager
{
    public static MessageAndCallback Parse(ClientPeer peer, MessageAndCallback input)
    {
        MessageAndCallback ReturnMessage = (MessageAndCallback)input.Clone();

        if (input.operationRequest != null)
        {
            ReturnMessage.Reset();
            ReturnMessage.operationResponse = OperationManager.Parse(peer, input.operationRequest);
            if (ReturnMessage.operationResponse != null)
            {
                ReturnMessage.MessageType = input.MessageType == RtsMessageType.InternalOperationRequest ? RtsMessageType.InternalOperationResponse : RtsMessageType.OperationResponse;
                Log.Debug("Operation Response: {resp}", ReturnMessage.operationResponse.ToString());
            }
        }
        if (input.IsInit != null)
        {
            ReturnMessage.Reset();
            ReturnMessage.MessageType = RtsMessageType.InitResponse;

        }
        //Log.Information(ReturnMessage.ToString());
        return ReturnMessage;
    }
}
