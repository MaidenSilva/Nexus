using System;
using System.IO;
using System.Threading.Tasks;
using Nexus.Discovery.Network;
using Xunit;

namespace Nexus.Tests;

public class OuiDatabaseTests
{
    private const string Sample =
        "Registry,Assignment,Organization Name,Organization Address\r\n" +
        "MA-L,001122,\"Acme, Inc.\",\"Rua 1\r\nSao Paulo\"\r\n" +
        "MA-L,3C1B2C,IEEE Registration Authority,\"x\"\r\n";

    private static OuiDatabase Load()
    {
        var db = new OuiDatabase();
        db.LoadCsv(Sample);
        return db;
    }

    private static string NewTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nexus-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    // URL local sem servidor: a conexao e recusada na hora (simula "sem internet").
    private const string UnreachableUrl = "http://127.0.0.1:1/oui.csv";

    [Fact]
    public void LoadCsv_ReadsQuotedFieldsAndSkipsHeader()
    {
        var db = new OuiDatabase();
        Assert.Equal(2, db.LoadCsv(Sample));
        Assert.Equal(2, db.Count);
    }

    [Fact]
    public void LoadCsv_WithoutValidRecords_ReturnsZero()
    {
        var db = new OuiDatabase();
        Assert.Equal(0, db.LoadCsv("<html><body>403 Forbidden</body></html>"));
        Assert.Equal(0, db.Count);
    }

    [Theory]
    [InlineData("00:11:22:33:44:55")]
    [InlineData("001122334455")]
    [InlineData("00-11-22-aa-bb-cc")]
    public void Lookup_AcceptsDifferentMacFormats(string mac)
    {
        Assert.Equal("Acme, Inc.", Load().Lookup(mac));
    }

    [Fact]
    public void Lookup_ReturnsNull_ForUnknownOrSubAllocatedBlocks()
    {
        var db = Load();
        Assert.Null(db.Lookup("AC:DE:48:00:00:01"));
        Assert.Null(db.Lookup("3C:1B:2C:00:00:01"));
        Assert.Null(db.Lookup(null));
    }

    [Fact]
    public void IsLocallyAdministered_DetectsPrivateMacs()
    {
        Assert.True(OuiDatabase.IsLocallyAdministered("02:11:22:33:44:55"));
        Assert.False(OuiDatabase.IsLocallyAdministered("00:11:22:33:44:55"));
    }

    [Fact]
    public async Task LoadOrDownload_WhenDownloadFails_DoesNotThrow_AndWarns()
    {
        var dir = NewTempDir();
        try
        {
            var path = Path.Combine(dir, "oui.csv");
            var db = await OuiDatabase.LoadOrDownloadAsync(path, default, UnreachableUrl);

            Assert.Equal(0, db.Count);
            Assert.NotNull(db.Warning);
            Assert.False(File.Exists(path));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task LoadOrDownload_FileWithoutValidRecords_WarnsAndRenamesFile()
    {
        var dir = NewTempDir();
        try
        {
            var path = Path.Combine(dir, "oui.csv");
            await File.WriteAllTextAsync(path, "<html>erro</html>");

            var db = await OuiDatabase.LoadOrDownloadAsync(path, default, UnreachableUrl);

            Assert.Equal(0, db.Count);
            Assert.NotNull(db.Warning);
            Assert.Contains("registros validos", db.Warning!);
            Assert.False(File.Exists(path));
            Assert.True(File.Exists(path + ".invalido"));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task LoadOrDownload_ValidExistingFile_LoadsWithoutWarning()
    {
        var dir = NewTempDir();
        try
        {
            var path = Path.Combine(dir, "oui.csv");
            await File.WriteAllTextAsync(path, Sample);

            var db = await OuiDatabase.LoadOrDownloadAsync(path, default, UnreachableUrl);

            Assert.Equal(2, db.Count);
            Assert.Null(db.Warning);
        }
        finally { Directory.Delete(dir, true); }
    }
}
