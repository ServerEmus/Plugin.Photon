using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Plugin.Photon.Managers;

internal static class AdvertisedAddressManager
{
    public static string GetAdvertisedAddress()
    {
        string configured = (PhotonPlugin.Cfg.ExternalAddress ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(configured) && !IsLoopback(configured))
            return configured;

        string detected = TryDetectLanIpv4();
        if (!string.IsNullOrWhiteSpace(detected))
            return detected;

        return string.IsNullOrWhiteSpace(configured) ? "127.0.0.1" : configured;
    }

    public static string BuildEndpoint(Enums.ConnectionProtocol protocol, Enums.ServerConnection serverConnection)
    {
        ushort port = Ports.ConnectionPorts.Get(protocol, serverConnection);
        return $"{GetAdvertisedAddress()}:{port}";
    }

    private static bool IsLoopback(string host)
    {
        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
            return true;

        if (IPAddress.TryParse(host, out var ip))
            return IPAddress.IsLoopback(ip);

        return false;
    }

    private static string TryDetectLanIpv4()
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up)
                continue;
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;

            var props = nic.GetIPProperties();
            foreach (var ua in props.UnicastAddresses)
            {
                var ip = ua.Address;
                if (ip.AddressFamily != AddressFamily.InterNetwork)
                    continue;
                if (IPAddress.IsLoopback(ip))
                    continue;

                byte[] bytes = ip.GetAddressBytes();
                bool privateRange = bytes[0] == 10
                    || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                    || (bytes[0] == 192 && bytes[1] == 168);
                if (privateRange)
                    return ip.ToString();
            }
        }

        return string.Empty;
    }
}
