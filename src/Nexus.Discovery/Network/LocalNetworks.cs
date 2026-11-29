using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Nexus.Discovery.Network;

public sealed record LocalNetwork(string InterfaceName, string IpAddress, string Cidr);

/// <summary>Lista as redes IPv4 das interfaces ativas deste computador.</summary>
public static class LocalNetworks
{
    public static IReadOnlyList<LocalNetwork> GetAll()
    {
        var list = new List<LocalNetwork>();

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;

            foreach (var ua in nic.GetIPProperties().UnicastAddresses)
            {
                if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;

                var b = ua.Address.GetAddressBytes();
                if (b[0] == 169 && b[1] == 254) continue; // sem DHCP (APIPA)

                int prefix = ua.PrefixLength;
                if (prefix < CidrRange.MinPrefix || prefix > 32) prefix = 24;

                uint addr = ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
                uint mask = uint.MaxValue << (32 - prefix);
                uint net = addr & mask;

                string cidr = $"{(net >> 24) & 255}.{(net >> 16) & 255}.{(net >> 8) & 255}.{net & 255}/{prefix}";
                list.Add(new LocalNetwork(nic.Name, ua.Address.ToString(), cidr));
            }
        }
        return list;
    }
}
