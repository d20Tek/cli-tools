using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers;

[TestClass]
public class DownloadsTableBuilderTests
{
    [TestMethod]
    public void Build_WithHeaderAndRows_ShouldRenderPackageDownloads()
    {
        // arrange
        var console = new TestConsole();
        var pkg1 = TestPackage.Create("Test.Package.1", 1);
        var pkg2 = TestPackage.Create("Test.Package.2", 1);
        PackageSnapshotEntity[] snapshots = [PackageSnapshotEntity.Create(101, pkg1), PackageSnapshotEntity.Create(202, pkg2)];

        // act
        var table = DownloadsTableBuilder.Create().WithHeader().WithRows(snapshots).Build();

        // assert
        console.Write(table);
        Assert.Contains("Package Id", console.Output);
        Assert.Contains("Downloads", console.Output);
        Assert.Contains("Test.Package.1", console.Output);
        Assert.Contains("101", console.Output);
        Assert.Contains("Test.Package.2", console.Output);
        Assert.Contains("202", console.Output);
    }

    [TestMethod]
    public void Build_WithLongIdsAndLargeCounts_FitsEightyColumnsWithSeparators()
    {
        // arrange
        var console = new TestConsole();
        console.Profile.Width = 80;
        var pkg1 = TestPackage.Create("D20Tek.Spectre.Console.Extensions.MoreContainers", 1);
        var pkg2 = TestPackage.Create("D20Tek.Spectre.Console.Extensions.Configuration", 1);
        PackageSnapshotEntity[] snapshots =
            [PackageSnapshotEntity.Create(4_700, pkg1), PackageSnapshotEntity.Create(223_668, pkg2)];

        // act
        var table = DownloadsTableBuilder.Create().WithHeader().WithRows(snapshots).WithTotals(snapshots).Build();

        // assert
        console.Write(table);
        var lines = console.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("D20Tek.Spectre.Console.Extensions.MoreContainers", console.Output);
        Assert.Contains("D20Tek.Spectre.Console.Extensions.Configuration", console.Output);
        Assert.Contains(4_700.ToString("N0"), console.Output);
        Assert.Contains(228_368.ToString("N0"), console.Output);
        Assert.HasCount(8, lines);
        Assert.IsTrue(lines.All(l => l.TrimEnd().Length <= 80));
    }

    [TestMethod]
    public void Build_WithNoRows_ShouldRenderEmptyMessage()
    {
        // arrange
        var console = new TestConsole();

        // act
        var table = DownloadsTableBuilder.Create().WithHeader().WithRows([]).Build();

        // assert
        console.Write(table);
        Assert.Contains("No package downloads exist", console.Output);
    }

    [TestMethod]
    public void Build_WithTotalsForSingleDay_ShouldSumAllPackages()
    {
        // arrange
        var console = new TestConsole();
        var pkg1 = TestPackage.Create("Test.Package.1", 1);
        var pkg2 = TestPackage.Create("Test.Package.2", 1);
        PackageSnapshotEntity[] snapshots = [PackageSnapshotEntity.Create(101, pkg1), PackageSnapshotEntity.Create(202, pkg2)];

        // act
        var table = DownloadsTableBuilder.Create().WithHeader().WithRows(snapshots).WithTotals(snapshots).Build();

        // assert
        console.Write(table);
        Assert.Contains("Total", console.Output);
        Assert.Contains("303", console.Output);
    }

    [TestMethod]
    public void Build_WithTotalsForMultipleDays_ShouldSumLatestSnapshotPerPackage()
    {
        // arrange
        var console = new TestConsole();
        var pkg1 = TestPackage.Create("Test.Package.1", 1);
        var pkg2 = TestPackage.Create("Test.Package.2", 1);
        PackageSnapshotEntity[] snapshots =
        [
            PackageSnapshotEntity.Create(100, pkg1, new DateOnly(2026, 12, 20)),
            PackageSnapshotEntity.Create(120, pkg1, new DateOnly(2026, 12, 22)),
            PackageSnapshotEntity.Create(110, pkg1, new DateOnly(2026, 12, 21)),
            PackageSnapshotEntity.Create(50, pkg2, new DateOnly(2026, 12, 20)),
            PackageSnapshotEntity.Create(60, pkg2, new DateOnly(2026, 12, 22)),
        ];

        // act
        var table = DownloadsTableBuilder.Create().WithHeader().WithTotals(snapshots).Build();

        // assert
        console.Write(table);
        Assert.Contains("Total", console.Output);
        Assert.Contains("180", console.Output);
        Assert.DoesNotContain("440", console.Output);
    }
}
