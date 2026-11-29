using Nexus.Discovery.Network;
using Xunit;

namespace Nexus.Tests;

public class CidrRangeTests
{
    [Fact]
    public void Slash24_Returns254Hosts()
    {
        var hosts = CidrRange.Parse("192.168.1.0/24");
        Assert.Equal(254, hosts.Count);
        Assert.Equal("192.168.1.1", hosts[0].ToString());
        Assert.Equal("192.168.1.254", hosts[^1].ToString());
    }

    [Fact]
    public void Slash30_Returns2Hosts()
    {
        Assert.Equal(2, CidrRange.Parse("10.0.0.0/30").Count);
    }

    [Fact]
    public void Slash32_ReturnsSingleHost()
    {
        var hosts = CidrRange.Parse("10.0.0.5/32");
        Assert.Single(hosts);
        Assert.Equal("10.0.0.5", hosts[0].ToString());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("192.168.1.0")]
    [InlineData("192.168.1.0/x")]
    public void InvalidFormat_Throws(string input)
    {
        Assert.Throws<FormatException>(() => CidrRange.Parse(input));
    }

    [Fact]
    public void TooLargeRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CidrRange.Parse("10.0.0.0/8"));
    }
}
