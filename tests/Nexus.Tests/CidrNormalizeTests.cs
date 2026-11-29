using System;
using Nexus.Discovery.Network;
using Xunit;

namespace Nexus.Tests;

public class CidrNormalizeTests
{
    [Theory]
    [InlineData("192.168.0.77/24", "192.168.0.0/24")]
    [InlineData("192.168.0.0/24", "192.168.0.0/24")]
    [InlineData("10.1.2.3/30", "10.1.2.0/30")]
    [InlineData("10.0.0.5/32", "10.0.0.5/32")]
    public void Normalize_ReturnsNetworkAddress(string input, string expected)
    {
        Assert.Equal(expected, CidrRange.Normalize(input));
    }

    [Fact]
    public void Normalize_RejectsInvalidInput()
    {
        Assert.Throws<FormatException>(() => CidrRange.Normalize("abc"));
        Assert.Throws<ArgumentOutOfRangeException>(() => CidrRange.Normalize("10.0.0.0/8"));
    }
}
