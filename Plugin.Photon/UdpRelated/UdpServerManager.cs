namespace Plugin.Photon.UdpRelated;

internal class UdpServerManager
{
    public static void Process(ref PhotonUdpSession session, ReadOnlySpan<byte> data)
    {
        // PING
        if (data.Length >= 12 && Convert.ToHexString(data[..12]) == "7D7D7D7D7D7D7D7D7D7D7D7D")
        {
            session.Session.Send(data);
            return;
        }

        // Process Packet.
        UdpPacketProcessor.ProcessPacket(ref session, data);

        // Process Queue
        UdpSender.SendQueue(session.Client.Challenge);
    }
}
