using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Nexus.Core.Devices;
using Nexus.Infrastructure.Persistence;
using Xunit;

namespace Nexus.Tests;

public class SchemaMigrationTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "nexus-schema-" + Guid.NewGuid().ToString("N"));
    private string DbPath => Path.Combine(_dir, "nexus.db");

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    [Fact]
    public void NewDatabase_IsCreatedAtCurrentVersion()
    {
        NexusDatabase.EnsureCreated(DbPath);

        Assert.Equal(SchemaMigrator.CurrentVersion, NexusDatabase.GetSchemaVersion(DbPath));
        using var db = NexusDatabase.CreateContext(DbPath);
        Assert.Equal(0, db.Alerts.Count());
        Assert.Equal(0, db.NetworkSnapshots.Count());
    }

    [Fact]
    public async Task OldDatabase_IsUpgraded_WithoutLosingData()
    {
        // 1) cria um banco "antigo": esquema dos Passos 4-6 (sem Alerts/NetworkSnapshots) e user_version 0
        NexusDatabase.EnsureCreated(DbPath);
        var inventory = new InventoryService(() => NexusDatabase.CreateContext(DbPath));
        await inventory.SaveScanAsync("192.168.0.0/24", new[]
        {
            new ObservedHost("192.168.0.7", "AA:00:00:00:00:07", null, IdentificationConfidence.DetectedOnly, true, 1)
        });
        using (var db = NexusDatabase.CreateContext(DbPath))
        {
            db.Database.ExecuteSqlRaw("DROP TABLE Alerts;");
            db.Database.ExecuteSqlRaw("DROP TABLE NetworkSnapshots;");
            db.Database.ExecuteSqlRaw("PRAGMA user_version = 0;");
        }
        Assert.Equal(0, NexusDatabase.GetSchemaVersion(DbPath));

        // 2) abre de novo: deve atualizar
        NexusDatabase.EnsureCreated(DbPath);

        Assert.Equal(SchemaMigrator.CurrentVersion, NexusDatabase.GetSchemaVersion(DbPath));
        Assert.Equal("192.168.0.7", Assert.Single(await inventory.ListAsync()).IpAddress); // dados preservados
        using var after = NexusDatabase.CreateContext(DbPath);
        Assert.Equal(0, after.Alerts.Count());
        Assert.Equal(0, after.NetworkSnapshots.Count());
    }

    [Fact]
    public void RunningTwice_IsHarmless()
    {
        NexusDatabase.EnsureCreated(DbPath);
        NexusDatabase.EnsureCreated(DbPath);

        Assert.Equal(SchemaMigrator.CurrentVersion, NexusDatabase.GetSchemaVersion(DbPath));
    }

    [Fact]
    public void DatabaseFromNewerNexus_IsRejected()
    {
        NexusDatabase.EnsureCreated(DbPath);
        using (var db = NexusDatabase.CreateContext(DbPath))
            db.Database.ExecuteSqlRaw("PRAGMA user_version = 99;");

        Assert.Throws<InvalidOperationException>(() => NexusDatabase.EnsureCreated(DbPath));
    }
}
