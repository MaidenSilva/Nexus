namespace Nexus.Core.Devices;

/// <summary>Quanto sabemos sobre quem e o equipamento. Nunca afirmar mais do que a evidencia.</summary>
public enum IdentificationConfidence
{
    DetectedOnly = 0,
    ManufacturerLikely = 1,
    ModelLikely = 2,
    ModelConfirmed = 3
}

/// <summary>1 Descoberto, 2 Integrado (consulta/monitora), 3 Controlavel (comandos testados).</summary>
public enum IntegrationLevel
{
    Discovered = 1,
    Integrated = 2,
    Controllable = 3
}

public enum DeviceStatus { Unknown, Online, Offline }

/// <summary>Modelo unificado de equipamento. Nenhum codigo de fabricante aqui.</summary>
public sealed class Device
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string IpAddress { get; set; } = "";
    public string? MacAddress { get; set; }
    public string? Hostname { get; set; }
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public string? Firmware { get; set; }
    public string Category { get; set; } = "Unknown";
    public string? Notes { get; set; }
    public DeviceStatus Status { get; set; } = DeviceStatus.Unknown;
    public IdentificationConfidence Confidence { get; set; } = IdentificationConfidence.DetectedOnly;
    public IntegrationLevel Level { get; set; } = IntegrationLevel.Discovered;
    public DateTimeOffset? LastSeen { get; set; }
    public List<string> Capabilities { get; } = new();
}

