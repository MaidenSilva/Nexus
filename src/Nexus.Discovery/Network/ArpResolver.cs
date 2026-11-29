using System;
using System.Buffers.Binary;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Nexus.Discovery.Network;

/// <summary>Resolve o MAC de um IP da mesma rede local via ARP (Windows). Funciona mesmo se o equipamento bloquear ping.</summary>
public static class ArpResolver
{
    // IPAddr e ULONG no Windows; macAddr e um buffer de SAIDA preenchido pela API.
    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern int SendARP(uint destIp, uint srcIp, [Out] byte[] macAddr, ref uint physicalAddrLen);

    /// <summary>
    /// Converte para o IPAddr do Windows: os bytes a.b.c.d ficam na memoria na ordem de rede.
    /// Lendo esses 4 bytes como uint little-endian, 192.168.0.1 vira 0x0100A8C0.
    /// </summary>
    public static uint ToNativeIpAddr(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork)
            throw new ArgumentException("Somente enderecos IPv4 sao suportados.", nameof(ip));
        return BinaryPrimitives.ReadUInt32LittleEndian(ip.GetAddressBytes());
    }

    /// <summary>Formata 6 bytes como AA:BB:CC:DD:EE:FF. Retorna null se invalido ou tudo zero.</summary>
    public static string? FormatMac(byte[] mac)
    {
        if (mac.Length != 6 || mac.All(b => b == 0)) return null;
        return string.Join(":", mac.Select(b => b.ToString("X2")));
    }

    public static string? TryGetMac(IPAddress ip)
    {
        if (!OperatingSystem.IsWindows() || ip.AddressFamily != AddressFamily.InterNetwork) return null;

        try
        {
            var mac = new byte[6];
            uint len = (uint)mac.Length;

            int rc = SendARP(ToNativeIpAddr(ip), 0, mac, ref len);
            if (rc != 0 || len != 6) return null;

            return FormatMac(mac);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }
}
