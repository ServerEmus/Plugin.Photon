using Plugin.Photon.Diagnostics;
using Plugin.Photon.Enums;
using Plugin.Photon.Ports;
using Serilog;
using ServerShared.EventArguments;
using ServerShared.Server;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Plugin.Photon.UdpRelated;

internal static class UdpSessionManager
{
    public static ConcurrentBag<PhotonUdpSession> Sessions = [];

    internal static void Received(object? sender, SessionBytesReceivedEventArgs args)
    {
        CoreUdpSession coreSession = (CoreUdpSession)sender!;
        var connectionType = ConnectionPorts.GetConnectionType(ConnectionProtocol.Udp, coreSession.Server.Port);
        PhotonUdpSession? session = Sessions.FirstOrDefault(x => x.Session == coreSession && x.Connection == connectionType);
        if (session == null)
        {
            session = new(coreSession);
            session.Client.ConnectionProtocol = ConnectionProtocol.Udp;
            session.Client.ServerConnection = session.Connection;
            Sessions.Add(session);
            if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceNetwork) PhotonTrace.TracePacket("session-new", session.Client, $"serverPort={coreSession.Server.Port}; bytes={args.Data.Length}");
        }

        if (PhotonPlugin.Cfg.Tracing.Enabled && PhotonPlugin.Cfg.Tracing.TraceNetwork) PhotonTrace.TracePacket("udp-received", session.Client, $"serverPort={coreSession.Server.Port}; bytes={args.Data.Length}");
        UdpServerManager.Process(ref session, args.Data.Span);
    }

    public static bool TryGetSession(int challenge, [NotNullWhen(true)] out PhotonUdpSession? session)
    {
        foreach (var item in Sessions)
        {
            if (item.Client.Challenge == challenge)
            {
                session = item;
                return true;
            }  
        }
        Log.Information("Could not get session with challenge: {challenge}", challenge);
        session = null;
        return false;
    }
}
