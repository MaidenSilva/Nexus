using System;
using System.Net;
using Nexus.Discovery.Network;
using Xunit;

namespace Nexus.Tests;

public class ArpResolverTests
{
    [Theory]
    [InlineData("192.168.0.1", 0x0100A8C0u)]
    [InlineData("10.0.0.5", 0x0500000Au)]
    [InlineData("255.255.255.255", 0xFFFFFFFFu)]
    public void ToNativeIpAddr_UsesWindowsIpAddrLayout(string ip, uint expected)
    {
        Assert.Equal(expected, ArpResolver.ToNativeIpAddr(IPAddress.Parse(ip)));
    }

    [Fact]
    public void ToNativeIpAddr_RejectsIPv6()
    {
        Assert.Throws<ArgumentException>(() => ArpResolver.ToNativeIpAddr(IPAddress.IPv6Loopback));
    }

    [Fact]
    public void FormatMac_FormatsSixBytes()
    {
        Assert.Equal("00:1A:2B:3C:4D:5E", ArpResolver.FormatMac(new byte[] { 0x00, 0x1A, 0x2B, 0x3C, 0x4D, 0x5E }));
    }

    [Fact]
    public void FormatMac_ReturnsNull_ForAllZeroOrWrongLength()
    {
        Assert.Null(ArpResolver.FormatMac(new byte[6]));
        Assert.Null(ArpResolver.FormatMac(new byte[] { 1, 2, 3 }));
    }

    [Fact]
    public void TryGetMac_DoesNotThrow_AndReturnsNullOutsideWindows()
    {
        var mac = ArpResolver.TryGetMac(IPAddress.Loopback);
        if (!OperatingSystem.IsWindows()) Assert.Null(mac);
    }
}
