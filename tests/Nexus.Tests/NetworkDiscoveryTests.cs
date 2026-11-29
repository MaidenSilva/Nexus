using System.Collections.Generic;
using System.Net;
using Nexus.Core.Devices;
using Nexus.Discovery.Network;
using Xunit;

namespace Nexus.Tests;

public class NetworkDiscoveryTests
{
    private static readonly IPAddress Ip1 = IPAddress.Parse("192.168.0.1");
    private static readonly IPAddress Ip2 = IPAddress.Parse("192.168.0.2");
    private static readonly IPAddress Ip3 = IPAddress.Parse("192.168.0.3");

    private static (IReadOnlyList<IPAddress>, Dictionary<IPAddress, PingResult>, Dictionary<IPAddress, string>) Data()
    {
        var hosts = new[] { Ip1, Ip2, Ip3 };
        var pings = new Dictionary<IPAddress, PingResult>
        {
            [Ip1] = new PingResult(Ip1, true, 2),    // responde ping e tem MAC
            [Ip2] = new PingResult(Ip2, false, -1),  // bloqueia ping, mas tem MAC (ARP)
            [Ip3] = new PingResult(Ip3, false, -1)   // nao responde nada
        };
        var macs = new Dictionary<IPAddress, string>
        {
            [Ip1] = "00:11:22:33:44:55",
            [Ip2] = "00:11:22:AA:BB:CC"
        };
        return (hosts, pings, macs);
    }

    [Fact]
    public void BuildResults_WithEmptyOuiDatabase_StillListsHostsFoundByPingAndArp()
    {
        var (hosts, pings, macs) = Data();
        var emptyOui = new OuiDatabase(); // simula download da IEEE que falhou

        var results = NetworkDiscovery.BuildResults(hosts, pings, macs, emptyOui);

        Assert.Equal(2, results.Count);
        Assert.Equal(Ip1, results[0].Address);
        Assert.True(results[0].PingAlive);
        Assert.Equal(Ip2, results[1].Address);
        Assert.False(results[1].PingAlive);
        Assert.Equal("00:11:22:AA:BB:CC", results[1].Mac);
        Assert.Null(results[0].Vendor);
        Assert.Equal(IdentificationConfidence.DetectedOnly, results[0].Confidence);
    }

    [Fact]
    public void BuildResults_WithOui_MarksManufacturerLikely()
    {
        var (hosts, pings, macs) = Data();
        var oui = new OuiDatabase();
        oui.LoadCsv("MA-L,001122,\"Acme, Inc.\",\"Rua 1\"\r\n");

        var results = NetworkDiscovery.BuildResults(hosts, pings, macs, oui);

        Assert.Equal(2, results.Count);
        Assert.Equal("Acme, Inc.", results[0].Vendor);
        Assert.Equal(IdentificationConfidence.ManufacturerLikely, results[0].Confidence);
    }
}
