using System;
using System.Collections.Generic;
using Nexus.Core.Devices;

namespace Nexus.Infrastructure.Persistence;

public sealed class OrganizationEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<SiteEntity> Sites { get; set; } = new();
}

public sealed class SiteEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public OrganizationEntity Organization { get; set; } = null!;
    public string Name { get; set; } = "";
    public string? Location { get; set; }
    public List<NetworkEntity> Networks { get; set; } = new();
}

public sealed class NetworkEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SiteId { get; set; }
    public SiteEntity Site { get; set; } = null!;
    public string Name { get; set; } = "";
    public string AddressRange { get; set; } = "";
    public int? Vlan { get; set; }
    public List<DeviceEntity> Devices { get; set; } = new();
}

public sealed class DeviceEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NetworkId { get; set; }
    public NetworkEntity Network { get; set; } = null!;

    public string IpAddress { get; set; } = "";
    public string? MacAddress { get; set; }
    public string? Hostname { get; set; }
    public string? CustomName { get; set; }
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public string? Firmware { get; set; }
    public string Category { get; set; } = "Unknown";
    public string? Notes { get; set; }

    public DeviceStatus Status { get; set; } = DeviceStatus.Unknown;
    public IdentificationConfidence Confidence { get; set; } = IdentificationConfidence.DetectedOnly;
    public IntegrationLevel Level { get; set; } = IntegrationLevel.Discovered;

    public DateTime FirstSeenUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeenUtc { get; set; }
}
