using System;

namespace Nexus.Infrastructure.Persistence;

/// <summary>Alerta aberto quando um equipamento para de responder e fechado quando volta. Tambem e o historico de quedas.</summary>
public sealed class AlertEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeviceId { get; set; }
    public DeviceEntity Device { get; set; } = null!;
    public string Kind { get; set; } = "DeviceOffline";
    public string Severity { get; set; } = "Critical";
    public DateTime OpenedUtc { get; set; }
    public DateTime? ClosedUtc { get; set; }
    public string Message { get; set; } = "";
}

/// <summary>Uma "foto" por ciclo de monitoramento: alimenta o grafico de Atividade da Rede.</summary>
public sealed class NetworkSnapshotEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CapturedUtc { get; set; }
    public int TotalDevices { get; set; }
    public int OnlineDevices { get; set; }
}
