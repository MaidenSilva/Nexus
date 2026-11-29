using Nexus.Core.Devices;

namespace Nexus.Core.Connectors;

public sealed record ConnectorInfo(string Name, string Protocol, string Version, string? Manufacturer = null);

public sealed record ProbeResult(
    bool Compatible,
    IdentificationConfidence Confidence,
    string? Manufacturer,
    string? Model,
    string? Firmware,
    IReadOnlyList<string> Capabilities);

/// <summary>Contrato unico de todo conector (SNMP, ONVIF, RTSP, HTTP, de fabricante, etc.).</summary>
public interface IConnector
{
    ConnectorInfo Info { get; }

    /// <summary>Verifica se este conector consegue falar com o equipamento e o que ele sabe sobre ele.</summary>
    Task<ProbeResult> ProbeAsync(Device device, CancellationToken ct = default);
}
