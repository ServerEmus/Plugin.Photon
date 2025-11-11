using Plugin.Photon.Enums;
using Plugin.Photon.Ports;
using Plugin.Photon.UdpRelated;
using ServerShared.Controllers;
using ServerShared.Server;

namespace Plugin.Photon.Managers;

public static class ServerManager
{
    public static void Start()
    {
        // Start servers on all ports.
        foreach (var serverPorts in ConnectionPorts.Ports)
        {
            bool foundNameServer = false;
            bool foundMasterServer = false;
            bool foundGameServer = false;
            bool isUdp = serverPorts.Protocol == ConnectionProtocol.Udp;
            bool isSecure = serverPorts.Protocol == ConnectionProtocol.WebSocketSecure;
            foreach (var server in ServerController.Servers.Where(server => server.IsUdp == isUdp && server.IsSecure == isSecure))
            {
                if (server.Port == serverPorts.NameServer)
                    foundNameServer = true;
                if (server.Port == serverPorts.MasterServer)
                    foundMasterServer = true;
                if (server.Port == serverPorts.GameServer)
                    foundGameServer = true;
            }

            // Since we cannot assign new connection to ports we do this instead.
            if (serverPorts.NameServer == serverPorts.MasterServer && !foundNameServer)
            {
                ServerController.Start(new ServerShared.CommonModels.ServerModel()
                {
                    Name = $"Photon_{serverPorts.Protocol}",
                    Port = serverPorts.NameServer,
                    IsSecure = isSecure,
                    IsUdp = isUdp,
                });
                continue;
            }

            if (!foundNameServer)
                ServerController.Start(new ServerShared.CommonModels.ServerModel()
                { 
                    Name = $"Photon_{serverPorts.Protocol}_Name", 
                    Port = serverPorts.NameServer,
                    IsSecure = isSecure,
                    IsUdp = isUdp,
                });

            if (!foundMasterServer)
                ServerController.Start(new ServerShared.CommonModels.ServerModel()
                {
                    Name = $"Photon_{serverPorts.Protocol}_Master",
                    Port = serverPorts.MasterServer,
                    IsSecure = isSecure,
                    IsUdp = isUdp,
                });

            if (!foundGameServer)
                ServerController.Start(new ServerShared.CommonModels.ServerModel()
                {
                    Name = $"Photon_{serverPorts.Protocol}_Game",
                    Port = serverPorts.GameServer,
                    IsSecure = isSecure,
                    IsUdp = isUdp,
                });
        }

        // TODO: Currently we only do UDP! In future we want to do a ws(s)/tcp 
        CoreUdpSession.OnBytesReceived += UdpSessionManager.Received;
    }

    public static void Stop()
    {
        CoreUdpSession.OnBytesReceived -= UdpSessionManager.Received;

        var photonServers = ServerController.Servers.Where(x => x.Name.StartsWith("Photon")).ToList();
        foreach (var item in photonServers)
        {
            ServerController.Stop(item, true);
        }

    }
}
