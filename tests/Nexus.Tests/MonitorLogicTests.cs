using Nexus.Core.Devices;
using Nexus.Core.Monitoring;
using Xunit;

namespace Nexus.Tests;

public class MonitorLogicTests
{
    [Fact]
    public void Reachable_WhenAlreadyOnline_NoTransition()
    {
        var r = MonitorLogic.Evaluate(DeviceStatus.Online, 2, true);
        Assert.Equal(DeviceStatus.Online, r.NewStatus);
        Assert.Equal(0, r.ConsecutiveFailures);
        Assert.Equal(StatusTransition.None, r.Transition);
    }

    [Theory]
    [InlineData(DeviceStatus.Offline)]
    [InlineData(DeviceStatus.Unknown)]
    public void Reachable_WhenNotOnline_WentOnline(DeviceStatus before)
    {
        var r = MonitorLogic.Evaluate(before, 5, true);
        Assert.Equal(DeviceStatus.Online, r.NewStatus);
        Assert.Equal(StatusTransition.WentOnline, r.Transition);
    }

    [Fact]
    public void Unreachable_BelowThreshold_KeepsStatus()
    {
        var r1 = MonitorLogic.Evaluate(DeviceStatus.Online, 0, false, 3);
        Assert.Equal(DeviceStatus.Online, r1.NewStatus);
        Assert.Equal(1, r1.ConsecutiveFailures);
        Assert.Equal(StatusTransition.None, r1.Transition);

        var r2 = MonitorLogic.Evaluate(DeviceStatus.Online, r1.ConsecutiveFailures, false, 3);
        Assert.Equal(DeviceStatus.Online, r2.NewStatus);
        Assert.Equal(2, r2.ConsecutiveFailures);
    }

    [Fact]
    public void Unreachable_AtThreshold_WentOffline()
    {
        var r = MonitorLogic.Evaluate(DeviceStatus.Online, 2, false, 3);
        Assert.Equal(DeviceStatus.Offline, r.NewStatus);
        Assert.Equal(3, r.ConsecutiveFailures);
        Assert.Equal(StatusTransition.WentOffline, r.Transition);
    }

    [Fact]
    public void Unreachable_WhenAlreadyOffline_NoNewTransition()
    {
        var r = MonitorLogic.Evaluate(DeviceStatus.Offline, 7, false, 3);
        Assert.Equal(DeviceStatus.Offline, r.NewStatus);
        Assert.Equal(8, r.ConsecutiveFailures);
        Assert.Equal(StatusTransition.None, r.Transition);
    }

    [Fact]
    public void Unreachable_FromUnknown_BelowThreshold_StaysUnknown()
    {
        var r = MonitorLogic.Evaluate(DeviceStatus.Unknown, 0, false, 3);
        Assert.Equal(DeviceStatus.Unknown, r.NewStatus);
        Assert.Equal(StatusTransition.None, r.Transition);
    }

    [Fact]
    public void Success_ResetsFailureCounter()
    {
        var failing = MonitorLogic.Evaluate(DeviceStatus.Online, 1, false, 3);
        var recovered = MonitorLogic.Evaluate(failing.NewStatus, failing.ConsecutiveFailures, true, 3);
        Assert.Equal(0, recovered.ConsecutiveFailures);
        Assert.Equal(StatusTransition.None, recovered.Transition);
    }

    [Fact]
    public void ThresholdBelowOne_IsTreatedAsOne()
    {
        var r = MonitorLogic.Evaluate(DeviceStatus.Online, 0, false, 0);
        Assert.Equal(DeviceStatus.Offline, r.NewStatus);
        Assert.Equal(StatusTransition.WentOffline, r.Transition);
    }
}
