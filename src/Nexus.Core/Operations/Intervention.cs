using System;

namespace Nexus.Core.Operations;

public class Intervention
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeviceId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;
}
