using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace Nexus.Discovery.Network;

/// <summary>Expande uma faixa CIDR IPv4 (ex.: 192.168.1.0/24) em enderecos de hosts.</summary>
public static class CidrRange
{
    /// <summary>Protecao: impede varreduras gigantes por engano (/16 = 65 mil enderecos).</summary>
    public const int MinPrefix = 16;

    private static (uint Network, uint Broadcast, int Prefix) ParseCore(string cidr)
    {
        var parts = (cidr ?? "").Split('/');
        if (parts.Length != 2
            || !IPAddress.TryParse(parts[0].Trim(), out var ip)
            || ip.AddressFamily != AddressFamily.InterNetwork
            || !int.TryParse(parts[1].Trim(), out var prefix))
        {
            throw new FormatException($"Faixa invalida: '{cidr}'. Use o formato 192.168.1.0/24.");
        }

        if (prefix < MinPrefix || prefix > 32)
            throw new ArgumentOutOfRangeException(nameof(cidr), $"Prefixo deve estar entre /{MinPrefix} e /32.");

        var b = ip.GetAddressBytes();
        uint addr = ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
        uint mask = uint.MaxValue << (32 - prefix);
        uint network = addr & mask;
        return (network, network | ~mask, prefix);
    }

    private static string ToIp(uint a) => $"{(a >> 24) & 255}.{(a >> 16) & 255}.{(a >> 8) & 255}.{a & 255}";

    /// <summary>Forma canonica da faixa: 192.168.0.77/24 vira 192.168.0.0/24.</summary>
    public static string Normalize(string cidr)
    {
        var (network, _, prefix) = ParseCore(cidr);
        return $"{ToIp(network)}/{prefix}";
    }

    public static IReadOnlyList<IPAddress> Parse(string cidr)
    {
        var (network, broadcast, prefix) = ParseCore(cidr);

        uint first = network, last = broadcast;
        if (prefix <= 30) { first = network + 1; last = broadcast - 1; }

        var list = new List<IPAddress>();
        for (uint a = first; a <= last; a++)
        {
            list.Add(new IPAddress(new[]
            {
                (byte)(a >> 24), (byte)(a >> 16), (byte)(a >> 8), (byte)a
            }));
            if (a == uint.MaxValue) break;
        }
        return list;
    }
}
