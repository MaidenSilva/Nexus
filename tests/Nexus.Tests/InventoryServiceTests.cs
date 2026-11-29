using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;
using Xunit;

namespace Nexus.Tests;

public class InventoryServiceTests : IDisposable
{
    private const string Net = "192.168.0.0/24";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "nexus-inv-" + Guid.NewGuid().ToString("N"));
    private readonly InventoryService _svc;

    public InventoryServiceTests()
    {
        var db = Path.Combine(_dir, "nexus.db");
        NexusDatabase.EnsureCreated(db);
        _svc = new InventoryService(() => NexusDatabase.CreateContext(db));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private static ObservedHost H(string ip, string? mac, string? vendor = null,
        IdentificationConfidence c = IdentificationConfidence.DetectedOnly)
        => new(ip, mac, vendor, c, true, 1);

    [Fact]
    public async Task FirstScan_InsertsHostsAsOnline()
    {
        var r = await _svc.SaveScanAsync(Net, new[]
        {
            H("192.168.0.1", "00:11:22:33:44:01"),
            H("192.168.0.10", "00:11:22:33:44:02")
        });

        Assert.Equal(2, r.Added);
        Assert.Equal(0, r.Updated);

        var items = await _svc.ListAsync();
        Assert.Equal(2, items.Count);
        Assert.True(items.All(i => i.Status == DeviceStatus.Online));
        Assert.True(items.All(i => i.Network == Net));
        Assert.Equal("192.168.0.1", items[0].IpAddress);   // ordenado por IP numerico
    }

    [Fact]
    public async Task SecondScan_UpdatesKnownAndMarksMissingOffline()
    {
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.1", "AA:00:00:00:00:01"), H("192.168.0.2", "AA:00:00:00:00:02") });
        var r = await _svc.SaveScanAsync(Net, new[] { H("192.168.0.1", "AA:00:00:00:00:01") });

        Assert.Equal(0, r.Added);
        Assert.Equal(1, r.Updated);
        Assert.Equal(1, r.MarkedOffline);

        var items = await _svc.ListAsync();
        Assert.Equal(2, items.Count);
        Assert.Equal(DeviceStatus.Online, items.Single(i => i.IpAddress == "192.168.0.1").Status);
        Assert.Equal(DeviceStatus.Offline, items.Single(i => i.IpAddress == "192.168.0.2").Status);
    }

    [Fact]
    public async Task SameMac_WithNewIp_UpdatesTheSameDevice()
    {
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.10", "00:11:22:33:44:55") });
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.20", "00:11:22:33:44:55") });

        var items = await _svc.ListAsync();
        Assert.Equal("192.168.0.20", Assert.Single(items).IpAddress);
    }

    [Fact]
    public async Task HostSeenWithoutMac_MatchesByIp()
    {
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.30", "00:11:22:33:44:66") });
        var r = await _svc.SaveScanAsync(Net, new[] { H("192.168.0.30", null) }); // ARP falhou desta vez

        Assert.Equal(0, r.Added);
        Assert.Equal(1, r.Updated);
        Assert.Equal("00:11:22:33:44:66", Assert.Single(await _svc.ListAsync()).MacAddress);
    }

    [Fact]
    public async Task LessInformationInLaterScan_DoesNotDowngradeManufacturer()
    {
        await _svc.SaveScanAsync(Net, new[]
            { H("192.168.0.5", "00:11:22:33:44:77", "Acme, Inc.", IdentificationConfidence.ManufacturerLikely) });
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.5", "00:11:22:33:44:77") });

        var item = Assert.Single(await _svc.ListAsync());
        Assert.Equal("Acme, Inc.", item.Manufacturer);
        Assert.Equal(IdentificationConfidence.ManufacturerLikely, item.Confidence);
    }

    [Fact]
    public async Task DataPersistsAcrossServiceInstances()
    {
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.9", "00:11:22:33:44:88") });

        var otherDb = Path.Combine(_dir, "nexus.db");
        var another = new InventoryService(() => NexusDatabase.CreateContext(otherDb));
        Assert.Single(await another.ListAsync());
    }
}
