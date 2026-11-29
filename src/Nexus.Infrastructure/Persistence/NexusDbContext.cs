using Microsoft.EntityFrameworkCore;
using Nexus.Core.Devices;
using Nexus.Core.Operations;

namespace Nexus.Infrastructure.Persistence;

public sealed class NexusDbContext : DbContext
{
public NexusDbContext(DbContextOptions<NexusDbContext> options) : base(options) { }

public DbSet<OrganizationEntity> Organizations => Set<OrganizationEntity>();
public DbSet<SiteEntity> Sites => Set<SiteEntity>();
public DbSet<NetworkEntity> Networks => Set<NetworkEntity>();
public DbSet<DeviceEntity> Devices => Set<DeviceEntity>();
public DbSet<DeviceCapability> DeviceCapabilities => Set<DeviceCapability>();
public DbSet<Intervention> Interventions => Set<Intervention>();
public DbSet<AlertEntity> Alerts => Set<AlertEntity>();
public DbSet<NetworkSnapshotEntity> NetworkSnapshots => Set<NetworkSnapshotEntity>();

protected override void OnModelCreating(ModelBuilder b)
{
    b.Entity<OrganizationEntity>(e =>
    {
        e.HasKey(x => x.Id);
        e.Property(x => x.Name).IsRequired().HasMaxLength(200);
    });

    b.Entity<SiteEntity>(e =>
    {
        e.HasKey(x => x.Id);
        e.Property(x => x.Name).IsRequired().HasMaxLength(200);
        e.HasOne(x => x.Organization).WithMany(o => o.Sites)
            .HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Cascade);
    });

    b.Entity<NetworkEntity>(e =>
    {
        e.HasKey(x => x.Id);
        e.Property(x => x.Name).IsRequired().HasMaxLength(200);
        e.Property(x => x.AddressRange).IsRequired().HasMaxLength(50);
        e.HasOne(x => x.Site).WithMany(s => s.Networks)
            .HasForeignKey(x => x.SiteId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.SiteId, x.AddressRange }).IsUnique();
    });

    b.Entity<DeviceEntity>(e =>
    {
        e.HasKey(x => x.Id);
        e.Property(x => x.IpAddress).IsRequired().HasMaxLength(45);
        e.Property(x => x.MacAddress).HasMaxLength(17);
        e.Property(x => x.Category).IsRequired().HasMaxLength(50);
        e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        e.Property(x => x.Confidence).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.Level).HasConversion<string>().HasMaxLength(20);
        e.HasOne(x => x.Network).WithMany(n => n.Devices)
            .HasForeignKey(x => x.NetworkId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.NetworkId, x.MacAddress });
        e.HasIndex(x => new { x.NetworkId, x.IpAddress });
    });

    b.Entity<AlertEntity>(e =>
    {
        e.HasKey(x => x.Id);
        e.Property(x => x.Kind).IsRequired().HasMaxLength(50);
        e.Property(x => x.Severity).IsRequired().HasMaxLength(20);
        e.Property(x => x.Message).IsRequired();
        e.HasOne(x => x.Device).WithMany()
            .HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.DeviceId, x.ClosedUtc });
        e.HasIndex(x => x.OpenedUtc);
    });

    b.Entity<NetworkSnapshotEntity>(e =>
    {
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.CapturedUtc);
    });
}
}
