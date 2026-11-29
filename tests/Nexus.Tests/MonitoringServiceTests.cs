using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nexus.Core.Devices;
using Nexus.Core.Monitoring;
using Nexus.Infrastructure.Persistence;
using Xunit;

namespace Nexus.Tests;

public class MonitoringServiceTests : IDisposable
{
    private const string Net = "192.168.0.0/24";

    private sealed class FakeProbe : IReachabilityProbe
    {
        public HashSet<string> Down { get; } = new();

        public Task<IReadOnlyDictionary<string, ProbeOutcome>> ProbeAsync(
            IReadOnlyList<string> ipAddresses, CancellationToken ct = default)
        {
            IReadOnlyDictionary<string, ProbeOutcome> r = ipAddresses.ToDictionary(
                ip => ip, ip => Down.Contains(ip) ? new ProbeOutcome(false, -1) : new ProbeOutcome(true, 1));
            return Task.FromResult(r);
        }
    }

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "nexus-mon-" + Guid.NewGuid().ToString("N"));
    private readonly FakeProbe _probe = new();
    private readonly InventoryService _inventory;
    private readonly MonitoringService _monitor;

    public MonitoringServiceTests()
    {
        var db = Path.Combine(_dir, "nexus.db");
        NexusDatabase.EnsureCreated(db);
        _inventory = new InventoryService(() => NexusDatabase.CreateContext(db));
        _monitor = new MonitoringService(() => NexusDatabase.CreateContext(db), _probe, failureThreshold: 3);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private static ObservedHost H(string ip, string mac) =>
        new(ip, mac, null, IdentificationConfidence.DetectedOnly, true, 1);

    private Task SeedAsync() => _inventory.SaveScanAsync(Net, new[]
    {
        H("192.168.0.1", "AA:00:00:00:00:01"),
        H("192.168.0.2", "AA:00:00:00:00:02")
    });

    private async Task<DeviceStatus> StatusOfAsync(string ip) =>
        (await _inventory.ListAsync()).Single(i => i.IpAddress == ip).Status;

    [Fact]
    public async Task NoDevices_DoesNothing()
    {
        var r = await _monitor.RunCycleAsync();

        Assert.Equal(0, r.Checked);
        Assert.Empty(await _monitor.GetActivityAsync(TimeSpan.FromHours(1)));
    }

    [Fact]
    public async Task Cycle_RecordsSnapshot()
    {
        await SeedAsync();
        await _monitor.RunCycleAsync();

        var point = Assert.Single(await _monitor.GetActivityAsync(TimeSpan.FromHours(1)));
        Assert.Equal(2, point.Total);
        Assert.Equal(2, point.Online);
    }

    [Fact]
    public async Task Device_GoesOffline_OnlyAfterThresholdFailures_AndOpensAlert()
    {
        await SeedAsync();
        _probe.Down.Add("192.168.0.2");

        await _monitor.RunCycleAsync();
        await _monitor.RunCycleAsync();
        Assert.Equal(DeviceStatus.Online, await StatusOfAsync("192.168.0.2"));
        Assert.Equal(0, await _monitor.CountActiveAlertsAsync());

        var third = await _monitor.RunCycleAsync();

        Assert.Equal(DeviceStatus.Offline, await StatusOfAsync("192.168.0.2"));
        Assert.Equal(1, third.AlertsOpened);
        Assert.Equal(1, await _monitor.CountActiveAlertsAsync());
        var alert = Assert.Single(await _monitor.ListAlertsAsync());
        Assert.True(alert.IsActive);
        Assert.Equal("192.168.0.2", alert.IpAddress);
    }

    [Fact]
    public async Task Device_Recovers_ClosesAlert()
    {
        await SeedAsync();
        _probe.Down.Add("192.168.0.2");
        for (int i = 0; i < 3; i++) await _monitor.RunCycleAsync();

        _probe.Down.Clear();
        var r = await _monitor.RunCycleAsync();

        Assert.Equal(DeviceStatus.Online, await StatusOfAsync("192.168.0.2"));
        Assert.Equal(1, r.AlertsClosed);
        Assert.Equal(0, await _monitor.CountActiveAlertsAsync());
        Assert.False(Assert.Single(await _monitor.ListAlertsAsync()).IsActive);
    }

    [Fact]
    public async Task OfflineFromScan_WithoutAlert_GetsAlertWhenStillUnreachable()
    {
        await SeedAsync();
        await _inventory.SaveScanAsync(Net, new[] { H("192.168.0.1", "AA:00:00:00:00:01") }); // .2 fica Offline pelo scan
        _probe.Down.Add("192.168.0.2");

        await _monitor.RunCycleAsync();

        Assert.Equal(DeviceStatus.Offline, await StatusOfAsync("192.168.0.2"));
        Assert.Equal(1, await _monitor.CountActiveAlertsAsync());
    }

    [Fact]
    public async Task Alert_IsNotDuplicated_WhileDeviceStaysOffline()
    {
        await SeedAsync();
        _probe.Down.Add("192.168.0.2");
        for (int i = 0; i < 6; i++) await _monitor.RunCycleAsync();

        Assert.Single(await _monitor.ListAlertsAsync());
    }
}
