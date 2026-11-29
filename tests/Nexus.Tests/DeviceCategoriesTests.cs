using System.Linq;
using Nexus.Core.Devices;
using Xunit;

namespace Nexus.Tests;

public class DeviceCategoriesTests
{
    [Fact]
    public void Keys_AreUnique_AndUnknownIsFirst()
    {
        Assert.Equal(DeviceCategories.All.Count, DeviceCategories.All.Select(c => c.Key).Distinct().Count());
        Assert.Equal(DeviceCategories.Unknown, DeviceCategories.All[0].Key);
    }

    [Theory]
    [InlineData("Camera", true)]
    [InlineData("Unknown", true)]
    [InlineData("camera", false)]
    [InlineData("Foo", false)]
    [InlineData("", false)]
    public void IsValid_AcceptsOnlyKnownKeys(string key, bool expected)
    {
        Assert.Equal(expected, DeviceCategories.IsValid(key));
    }

    [Fact]
    public void IsValid_RejectsNull()
    {
        Assert.False(DeviceCategories.IsValid(null));
    }

    [Fact]
    public void Label_ReturnsPortugueseLabel_AndFallsBackToKey()
    {
        Assert.Equal("Roteador", DeviceCategories.Label("Router"));
        Assert.Equal("Desconhecido", DeviceCategories.Label("Unknown"));
        Assert.Equal("TipoAntigo", DeviceCategories.Label("TipoAntigo"));
    }

    [Fact]
    public void IndexOf_FindsKey_AndDefaultsToUnknown()
    {
        Assert.Equal(1, DeviceCategories.IndexOf("Router"));
        Assert.Equal(0, DeviceCategories.IndexOf("NaoExiste"));
    }
}
