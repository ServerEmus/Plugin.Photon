using Plugin.Photon.UdpRelated;
using ServerShared.Server;
using System.Collections.Concurrent;

namespace Plugin.Photon.Managers;

internal static class UdpSessionManager
{
    public static ConcurrentBag<UdpSession> Sessions = [];

    internal static void Received(object? sender, byte[] bytes)
    {
        CoreUdpSession coreSession = (CoreUdpSession)sender!;
        UdpSession? session = Sessions.FirstOrDefault(x => x.Session == coreSession);
        if (session == null)
        {
            session = new(coreSession);
            Sessions.Add(session);
        }

        switch (session.Connection)
        {
            case Enums.ServerConnection.None:
                return;
            case Enums.ServerConnection.MasterServer:
                UdpMasterServerManager.Process(ref session, bytes);
                break;
            case Enums.ServerConnection.GameServer:
                UdpMasterServerManager.Process(ref session, bytes);
                break;
            case Enums.ServerConnection.NameServer:
                UdpMasterServerManager.Process(ref session, bytes);
                break;
            default:
                return;
        }
    }
}
