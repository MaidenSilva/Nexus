using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nexus.Core.Monitoring;

namespace Nexus.Discovery.Network;

/// <summary>Verifica disponibilidade por ICMP (ping), com limite de concorrencia.</summary>
public sealed class PingProbe : IReachabilityProbe
{
    private readonly int _concurrency;
    private readonly int _timeoutMs;

    public PingProbe(int concurrency = 32, int timeoutMs = 1000)
    {
        _concurrency = concurrency;
        _timeoutMs = timeoutMs;
    }

    public async Task<IReadOnlyDictionary<string, ProbeOutcome>> ProbeAsync(
        IReadOnlyList<string> ipAddresses, CancellationToken ct = default)
    {
        var result = new Dictionary<string, ProbeOutcome>();
        var parsed = new Dictionary<string, IPAddress>();

        foreach (var text in ipAddresses.Distinct())
        {
            if (IPAddress.TryParse(text, out var ip) && ip.AddressFamily == AddressFamily.InterNetwork)
                parsed[text] = ip;
            else
                result[text] = new ProbeOutcome(false, -1); // endereco invalido nunca responde
        }

        if (parsed.Count == 0) return result;

        var pings = await new PingScanner()
            .ScanAsync(parsed.Values.Distinct().ToList(), _concurrency, _timeoutMs, null, ct)
            .ConfigureAwait(false);
        var byAddress = pings.ToDictionary(p => p.Address);

        foreach (var (text, ip) in parsed)
        {
            result[text] = byAddress.TryGetValue(ip, out var p)
                ? new ProbeOutcome(p.Alive, p.RoundTripMs)
                : new ProbeOutcome(false, -1);
        }
        return result;
    }
}
