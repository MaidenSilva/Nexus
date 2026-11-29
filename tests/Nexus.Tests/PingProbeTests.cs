using System;
using System.Threading.Tasks;
using Nexus.Discovery.Network;
using Xunit;

namespace Nexus.Tests;

public class PingProbeTests
{
    [Fact]
    public async Task EmptyList_ReturnsEmpty()
    {
        var result = await new PingProbe().ProbeAsync(Array.Empty<string>());
        Assert.Empty(result);
    }

    [Fact]
    public async Task InvalidAddresses_AreUnreachable_WithoutThrowing()
    {
        var result = await new PingProbe().ProbeAsync(new[] { "abc", "999.1.1.1", "" });

        Assert.Equal(3, result.Count);
        Assert.False(result["abc"].Reachable);
        Assert.False(result["999.1.1.1"].Reachable);
        Assert.False(result[""].Reachable);
    }
}
