using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;
using Xunit;

namespace Nexus.Tests;

public class InventoryMetadataTests : IDisposable
{
    private const string Net = "192.168.0.0/24";

    private readonly string _dir = Path.Combine(Path.GetTempPath(), "nexus-meta-" + Guid.NewGuid().ToString("N"));
    private readonly InventoryService _svc;

    public InventoryMetadataTests()
    {
        var db = Path.Combine(_dir, "nexus.db");
        NexusDatabase.EnsureCreated(db);
        _svc = new InventoryService(() => NexusDatabase.CreateContext(db));
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    private static ObservedHost H(string ip, string mac) =>
        new(ip, mac, null, IdentificationConfidence.DetectedOnly, true, 1);

    private async Task<Guid> SeedOneAsync()
    {
        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.10", "00:11:22:33:44:55") });
        return (await _svc.ListAsync()).Single().Id;
    }

    [Fact]
    public async Task UpdateMetadata_SavesNameCategoryAndNotes()
    {
        var id = await SeedOneAsync();

        bool ok = await _svc.UpdateMetadataAsync(id, new DeviceMetadata("  Câmera Portaria  ", "Camera", "Lente suja"));

        Assert.True(ok);
        var item = Assert.Single(await _svc.ListAsync());
        Assert.Equal("Câmera Portaria", item.CustomName);
        Assert.Equal("Câmera Portaria", item.Name);
        Assert.Equal("Camera", item.Category);
        Assert.Equal("Lente suja", item.Notes);
    }

    [Fact]
    public async Task Metadata_IsPreservedByLaterScans()
    {
        var id = await SeedOneAsync();
        await _svc.UpdateMetadataAsync(id, new DeviceMetadata("Switch Rack", "Switch", "Porta 24 com defeito"));

        await _svc.SaveScanAsync(Net, new[] { H("192.168.0.99", "00:11:22:33:44:55") }); // mesmo MAC, IP novo

        var item = Assert.Single(await _svc.ListAsync());
        Assert.Equal("192.168.0.99", item.IpAddress);
        Assert.Equal("Switch Rack", item.CustomName);
        Assert.Equal("Switch", item.Category);
        Assert.Equal("Porta 24 com defeito", item.Notes);
    }

    [Fact]
    public async Task EmptyNameAndNotes_BecomeNull()
    {
        var id = await SeedOneAsync();
        await _svc.UpdateMetadataAsync(id, new DeviceMetadata("Algo", "Router", "nota"));

        await _svc.UpdateMetadataAsync(id, new DeviceMetadata("   ", "Router", ""));

        var item = Assert.Single(await _svc.ListAsync());
        Assert.Null(item.CustomName);
        Assert.Null(item.Notes);
        Assert.Equal("Router", item.Category);
    }

    [Fact]
    public async Task InvalidCategory_Throws_AndChangesNothing()
    {
        var id = await SeedOneAsync();

        await Assert.ThrowsAsync<ArgumentException>(
            () => _svc.UpdateMetadataAsync(id, new DeviceMetadata("X", "NaoExiste", null)));

        Assert.Equal("Unknown", Assert.Single(await _svc.ListAsync()).Category);
    }

    [Fact]
    public async Task TooLongName_Throws()
    {
        var id = await SeedOneAsync();
        var longName = new string('a', InventoryService.MaxNameLength + 1);

        await Assert.ThrowsAsync<ArgumentException>(
            () => _svc.UpdateMetadataAsync(id, new DeviceMetadata(longName, "Camera", null)));
    }

    [Fact]
    public async Task UnknownId_ReturnsFalse()
    {
        bool ok = await _svc.UpdateMetadataAsync(Guid.NewGuid(), new DeviceMetadata("X", "Camera", null));
        Assert.False(ok);
    }
}
