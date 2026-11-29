using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Nexus.Core.Devices;

namespace Nexus.Discovery.Network;

public sealed record DiscoveredHost(
    IPAddress Address,
    bool PingAlive,
    long RoundTripMs,
    string? Mac,
    string? Vendor,
    IdentificationConfidence Confidence,
    string? Hostname = null);

/// <summary>Orquestra a descoberta: ping + ARP (MAC) + fabricante provavel (OUI) + hostname reverso.</summary>
public sealed class NetworkDiscovery
{
    private const int ArpConcurrency = 64;
    private const int DnsConcurrency = 32;
    private const int DnsTimeoutMs = 400;
    private const int MaxHostsForFullArp = 1024;

    private readonly OuiDatabase _oui;
    public NetworkDiscovery(OuiDatabase oui) => _oui = oui;

    public async Task<IReadOnlyList<DiscoveredHost>> ScanAsync(
        IReadOnlyList<IPAddress> hosts,
        IProgress<string>? status = null,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        // Fase 1: ping (0-50%)
        status?.Report("Fase 1/2: verificando respostas (ping)...");
        var pingProgress = progress is null
            ? null
            : new Progress<int>(d => progress.Report(d * 50.0 / Math.Max(1, hosts.Count)));
        var pings = await new PingScanner().ScanAsync(hosts, 32, 1000, pingProgress, ct).ConfigureAwait(false);
        var pingMap = pings.ToDictionary(p => p.Address);

        // Fase 2: ARP (50-100%). Em faixas muito grandes, so consulta quem respondeu ao ping.
        var arpTargets = hosts.Count <= MaxHostsForFullArp
            ? hosts
            : pings.Where(p => p.Alive).Select(p => p.Address).ToList();

        status?.Report("Fase 2/2: lendo enderecos MAC (ARP)...");
        var macs = new ConcurrentDictionary<IPAddress, string>();
        using var gate = new SemaphoreSlim(ArpConcurrency);
        int done = 0;

        await Task.WhenAll(arpTargets.Select(async ip =>
        {
            await gate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                // SendARP bloqueia a thread; LongRunning evita travar o pool de threads.
                var mac = await Task.Factory.StartNew(
                    () => ArpResolver.TryGetMac(ip), ct,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default).ConfigureAwait(false);
                if (mac is not null) macs[ip] = mac;
            }
            finally
            {
                gate.Release();
                int d = Interlocked.Increment(ref done);
                progress?.Report(50 + d * 50.0 / Math.Max(1, arpTargets.Count));
            }
        })).ConfigureAwait(false);

        var baseResults = BuildResults(hosts, pingMap, macs, _oui);
        if (baseResults.Count == 0) return baseResults;

        var hostnames = new ConcurrentDictionary<IPAddress, string>();
        using var dnsGate = new SemaphoreSlim(DnsConcurrency);

        await Task.WhenAll(baseResults.Select(async host =>
        {
            await dnsGate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                var resolved = await TryResolveHostnameAsync(host.Address, ct).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(resolved))
                    hostnames[host.Address] = resolved;
            }
            finally
            {
                dnsGate.Release();
            }
        })).ConfigureAwait(false);

        return baseResults
            .Select(h => hostnames.TryGetValue(h.Address, out var name) ? h with { Hostname = name } : h)
            .ToList();
    }

    private static async Task<string?> TryResolveHostnameAsync(IPAddress address, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(DnsTimeoutMs);
            var entry = await Dns.GetHostEntryAsync(address).WaitAsync(cts.Token).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(entry.HostName) ? null : entry.HostName.Trim();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
        catch (SocketException)
        {
            return null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Junta ping + MAC + fabricante. Entra na lista quem respondeu ping OU teve MAC resolvido.
    /// Se a base de fabricantes estiver vazia (ex.: download falhou), os equipamentos continuam
    /// aparecendo, apenas como "apenas detectado".
    /// </summary>
    public static IReadOnlyList<DiscoveredHost> BuildResults(
        IReadOnlyList<IPAddress> hosts,
        IReadOnlyDictionary<IPAddress, PingResult> pings,
        IReadOnlyDictionary<IPAddress, string> macs,
        OuiDatabase oui)
    {
        var results = new List<DiscoveredHost>();
        foreach (var ip in hosts)
        {
            pings.TryGetValue(ip, out var p);
            macs.TryGetValue(ip, out var mac);

            bool alive = p?.Alive ?? false;
            if (!alive && mac is null) continue;

            var vendor = oui.Lookup(mac);
            results.Add(new DiscoveredHost(
                ip, alive, alive ? p!.RoundTripMs : -1, mac, vendor,
                vendor is null ? IdentificationConfidence.DetectedOnly : IdentificationConfidence.ManufacturerLikely));
        }
        return results;
    }
}
