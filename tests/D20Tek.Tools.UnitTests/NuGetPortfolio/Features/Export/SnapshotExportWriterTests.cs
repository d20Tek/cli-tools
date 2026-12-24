using D20Tek.NuGet.Portfolio.Features.Export;
using System.Text.Json;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Export;

[TestClass]
public class SnapshotExportWriterTests
{
    private static readonly DateOnly _date = new(2026, 12, 24);

    [TestMethod]
    public void Write_WithPackageRowsAsCsv_WritesHeaderAndRows()
    {
        // arrange
        PackageDownloadRow[] rows = [new("Alpha", _date, 12_345)];

        // act
        var result = SnapshotExportWriter.Write(rows, ExportFormat.Csv);

        // assert
        Assert.AreEqual("packageId,date,downloads\r\nAlpha,2026-12-24,12345\r\n", result);
    }

    [TestMethod]
    public void Write_WithVersionRowsAsCsv_QuotesFieldsThatNeedIt()
    {
        // arrange
        VersionDownloadRow[] rows = [new("A,B", "1.0\"x", _date, 5), new("C", "line\nbreak", _date, 6)];

        // act
        var result = SnapshotExportWriter.Write(rows, ExportFormat.Csv);

        // assert
        Assert.AreEqual(
            "packageId,version,date,downloads\r\n" +
            "\"A,B\",\"1.0\"\"x\",2026-12-24,5\r\n" +
            "C,\"line\nbreak\",2026-12-24,6\r\n",
            result);
    }

    [TestMethod]
    public void Write_WithPackageRowsAsJson_WritesCamelCaseIsoDates()
    {
        // arrange
        PackageDownloadRow[] rows = [new("Alpha", _date, 12_345)];

        // act
        var result = SnapshotExportWriter.Write(rows, ExportFormat.Json);

        // assert
        var item = JsonDocument.Parse(result).RootElement[0];
        Assert.AreEqual("Alpha", item.GetProperty("packageId").GetString());
        Assert.AreEqual("2026-12-24", item.GetProperty("date").GetString());
        Assert.AreEqual(12_345, item.GetProperty("downloads").GetInt64());
    }

    [TestMethod]
    public void Write_WithVersionRowsAsJson_IncludesVersion()
    {
        // arrange
        VersionDownloadRow[] rows = [new("Alpha", "2.0.0", _date, 7)];

        // act
        var result = SnapshotExportWriter.Write(rows, ExportFormat.Json);

        // assert
        var item = JsonDocument.Parse(result).RootElement[0];
        Assert.AreEqual("2.0.0", item.GetProperty("version").GetString());
        Assert.AreEqual(7, item.GetProperty("downloads").GetInt64());
    }

    [TestMethod]
    public void Write_WithNoRows_WritesHeaderOrEmptyArray()
    {
        // arrange

        // act
        var csv = SnapshotExportWriter.Write(Array.Empty<PackageDownloadRow>(), ExportFormat.Csv);
        var json = SnapshotExportWriter.Write(Array.Empty<VersionDownloadRow>(), ExportFormat.Json);

        // assert
        Assert.AreEqual("packageId,date,downloads\r\n", csv);
        Assert.AreEqual("[]", json);
    }

    [TestMethod]
    public void ExportRows_ConstructorAndWith_SetAllProperties()
    {
        // arrange
        var row = new PackageDownloadRow("Alpha", _date, 1);
        var version = new VersionDownloadRow("Alpha", "1.0.0", _date, 1);

        // act
        var changedRow = row with { PackageId = "Beta", Date = _date.AddDays(-1), Downloads = 2 };
        var changedVersion =
            version with { PackageId = "Beta", Version = "2.0.0", Date = _date.AddDays(-1), Downloads = 2 };

        // assert
        Assert.AreEqual(new PackageDownloadRow("Beta", _date.AddDays(-1), 2), changedRow);
        Assert.AreEqual(new VersionDownloadRow("Beta", "2.0.0", _date.AddDays(-1), 2), changedVersion);
        Assert.AreNotEqual(row, changedRow);
        Assert.AreNotEqual(version, changedVersion);
    }
}
