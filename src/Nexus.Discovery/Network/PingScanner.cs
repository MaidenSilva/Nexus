using System.Collections.Concurrent;
using System.Net;
using System.Net.NetworkInformation;

namespace Nexus.Discovery.Network;

public sealed record PingResult(IPAddress Address, bool Alive, long RoundTripMs);

/// <summary>Varredura ICMP com limite de concorrencia (para nao derrubar equipamentos frageis).</summary>
public sealed class PingScanner
{
    public async Task<IReadOnlyList<PingResult>> ScanAsync(
        IEnumerable<IPAddress> addresses,
        int maxConcurrency = 32,
        int timeoutMs = 1000,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        if (maxConcurrency < 1) maxConcurrency = 1;

        using var gate = new SemaphoreSlim(maxConcurrency);
        var results = new ConcurrentBag<PingResult>();
        int done = 0;

        var tasks = addresses.Select(async ip =>
        {
            await gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                using var ping = new Ping();
                try
                {
                    var reply = await ping.SendPingAsync(ip, timeoutMs).ConfigureAwait(false);
                    bool ok = reply.Status == IPStatus.Success;
                    results.Add(new PingResult(ip, ok, ok ? reply.RoundtripTime : -1));
                }
                catch (PingException)
                {
                    results.Add(new PingResult(ip, false, -1));
                }
            }
            finally
            {
                gate.Release();
                progress?.Report(Interlocked.Increment(ref done));
            }
        }).ToList();

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return results.OrderBy(r => ToUInt(r.Address)).ToList();
    }

    private static uint ToUInt(IPAddress ip)
    {
        var b = ip.GetAddressBytes();
        return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
    }
}
