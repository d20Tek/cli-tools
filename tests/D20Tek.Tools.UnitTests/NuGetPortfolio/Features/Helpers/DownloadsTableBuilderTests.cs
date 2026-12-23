using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Helpers;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers;

[TestClass]
public class DownloadsTableBuilderTests
{
    [TestMethod]
    public void Build_WithHeaderAndRows_ShouldRenderPackageDownloads()
    {
        // arrange
        var console = new TestConsole();
        var pkg1 = TrackedPackageEntity.Create("Test.Package.1", 1).GetValue();
        var pkg2 = TrackedPackageEntity.Create("Test.Package.2", 1).GetValue();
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
        var pkg1 = TrackedPackageEntity.Create("Test.Package.1", 1).GetValue();
        var pkg2 = TrackedPackageEntity.Create("Test.Package.2", 1).GetValue();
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
        var pkg1 = TrackedPackageEntity.Create("Test.Package.1", 1).GetValue();
        var pkg2 = TrackedPackageEntity.Create("Test.Package.2", 1).GetValue();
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
        Assert.Contains("180", console.Output);
        Assert.DoesNotContain("440", console.Output);
    }
}
