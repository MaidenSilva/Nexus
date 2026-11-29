namespace Nexus.Core.Devices;

/// <summary>
/// O que a descoberta observou sobre um equipamento em um scan. E o contrato entre a descoberta
/// e o inventario, para que a camada de persistencia nao dependa do motor de descoberta.
/// </summary>
public sealed record ObservedHost(
    string IpAddress,
    string? Mac,
    string? Vendor,
    IdentificationConfidence Confidence,
    bool PingAlive,
    long RoundTripMs,
    string? Hostname = null);
