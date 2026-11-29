using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Devices;
using Nexus.Core.Monitoring;

namespace Nexus.Infrastructure.Persistence;

public sealed record MonitorCycleResult(DateTime CompletedUtc, int Checked, int Online, int Offline, int AlertsOpened, int AlertsClosed);

public sealed record ActivityPoint(DateTime CapturedUtc, int Total, int Online);

public sealed record AlertItem(
    Guid Id, Guid DeviceId, string DeviceName, string IpAddress, string Severity, string Message,
    DateTime OpenedUtc, DateTime? ClosedUtc)
{
    public bool IsActive => ClosedUtc is null;
}

/// <summary>
/// Um ciclo de monitoramento: verifica todos os equipamentos do inventario, atualiza o estado
/// (com tolerancia a falhas), abre/fecha alertas e grava uma foto para o grafico de atividade.
/// </summary>
public sealed class MonitoringService
{
    public static readonly TimeSpan SnapshotRetention = TimeSpan.FromDays(7);

    private readonly Func<NexusDbContext> _factory;
    private readonly IReachabilityProbe _probe;
    private readonly int _failureThreshold;
    private readonly Dictionary<Guid, int> _failures = new(); // falhas seguidas por equipamento (em memoria)

    public MonitoringService(
        Func<NexusDbContext> factory, IReachabilityProbe probe, int failureThreshold = MonitorLogic.DefaultFailureThreshold)
    {
        _factory = factory;
        _probe = probe;
        _failureThreshold = failureThreshold;
    }

    public async Task<MonitorCycleResult> RunCycleAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        await using var db = _factory();

        var devices = await db.Devices.ToListAsync(ct).ConfigureAwait(false);
        if (devices.Count == 0) return new MonitorCycleResult(now, 0, 0, 0, 0, 0);

        var outcomes = await _probe.ProbeAsync(devices.Select(d => d.IpAddress).Distinct().ToList(), ct).ConfigureAwait(false);

        var openAlerts = await db.Alerts.Where(a => a.ClosedUtc == null).ToListAsync(ct).ConfigureAwait(false);
        var openByDevice = openAlerts.GroupBy(a => a.DeviceId).ToDictionary(g => g.Key, g => g.ToList());

        int opened = 0, closed = 0;

        foreach (var d in devices)
        {
            bool reachable = outcomes.TryGetValue(d.IpAddress, out var outcome) && outcome.Reachable;

            _failures.TryGetValue(d.Id, out int failures);
            var result = MonitorLogic.Evaluate(d.Status, failures, reachable, _failureThreshold);
            _failures[d.Id] = result.ConsecutiveFailures;

            d.Status = result.NewStatus;
            if (reachable) d.LastSeenUtc = now;

            // Reconciliacao: o alerta sempre reflete o estado atual (tambem cobre "Offline vindo de um scan").
            bool hasOpen = openByDevice.TryGetValue(d.Id, out var list) && list.Count > 0;
            if (d.Status == DeviceStatus.Offline && !hasOpen)
            {
                db.Alerts.Add(new AlertEntity
                {
                    DeviceId = d.Id,
                    OpenedUtc = now,
                    Message = $"{DisplayName(d)} ({d.IpAddress}) parou de responder."
                });
                opened++;
            }
            else if (d.Status == DeviceStatus.Online && hasOpen)
            {
                foreach (var a in list!) a.ClosedUtc = now;
                closed += list!.Count;
            }
        }

        var known = devices.Select(d => d.Id).ToHashSet();
        foreach (var gone in _failures.Keys.Where(k => !known.Contains(k)).ToList()) _failures.Remove(gone);

        int online = devices.Count(d => d.Status == DeviceStatus.Online);
        int offline = devices.Count(d => d.Status == DeviceStatus.Offline);

        db.NetworkSnapshots.Add(new NetworkSnapshotEntity
        {
            CapturedUtc = now, TotalDevices = devices.Count, OnlineDevices = online
        });
        await db.SaveChangesAsync(ct).ConfigureAwait(false);

        var cutoff = now - SnapshotRetention;
        await db.NetworkSnapshots.Where(s => s.CapturedUtc < cutoff).ExecuteDeleteAsync(ct).ConfigureAwait(false);

        return new MonitorCycleResult(now, devices.Count, online, offline, opened, closed);
    }

    public async Task<IReadOnlyList<ActivityPoint>> GetActivityAsync(TimeSpan window, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow - window;
        await using var db = _factory();
        var rows = await db.NetworkSnapshots.AsNoTracking()
            .Where(s => s.CapturedUtc >= since)
            .OrderBy(s => s.CapturedUtc)
            .ToListAsync(ct).ConfigureAwait(false);

        return rows.Select(s => new ActivityPoint(
            DateTime.SpecifyKind(s.CapturedUtc, DateTimeKind.Utc), s.TotalDevices, s.OnlineDevices)).ToList();
    }

    public async Task<int> CountActiveAlertsAsync(CancellationToken ct = default)
    {
        await using var db = _factory();
        return await db.Alerts.CountAsync(a => a.ClosedUtc == null, ct).ConfigureAwait(false);
    }

    /// <summary>Alertas mais recentes primeiro (ativos e resolvidos).</summary>
    public async Task<IReadOnlyList<AlertItem>> ListAlertsAsync(int max = 200, CancellationToken ct = default)
    {
        await using var db = _factory();
        var rows = await db.Alerts.AsNoTracking().Include(a => a.Device)
            .OrderByDescending(a => a.OpenedUtc)
            .Take(max)
            .ToListAsync(ct).ConfigureAwait(false);

        return rows.Select(a => new AlertItem(
            a.Id, a.DeviceId, DisplayName(a.Device), a.Device.IpAddress, a.Severity, a.Message,
            DateTime.SpecifyKind(a.OpenedUtc, DateTimeKind.Utc),
            a.ClosedUtc is null ? null : DateTime.SpecifyKind(a.ClosedUtc.Value, DateTimeKind.Utc))).ToList();
    }

    private static string DisplayName(DeviceEntity d) => d.CustomName ?? d.Hostname ?? d.Manufacturer ?? d.IpAddress;
}
