using System;

namespace Nexus.Core.Devices;

public class DeviceCapability
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DeviceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public bool IsTested { get; set; }
}
