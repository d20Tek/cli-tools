using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Persistence;

[TestClass]
public class VersionSnapshotRulesTests
{
    private static readonly DateOnly _day1 = new(2026, 12, 21);
    private static readonly DateOnly _day2 = new(2026, 12, 22);

    [TestMethod]
    public async Task SaveDownloadResults_OnFirstDay_InsertsEveryVersion()
    {
        // arrange
        var db = CreateDatabase();

        // act
        var result = await db.SaveDownloadResults(Results(db, _day1, ("1.0.0", 4), ("1.1.0", 6)));

        // assert
        Assert.AreEqual(2, result.GetValue().VersionsChanged);
        Assert.AreEqual(2, db.PackageVersionSnapshots.Count(v => v.SnapshotDate == _day1));
        Assert.AreEqual(0, result.GetValue().Unchanged);
    }

    [TestMethod]
    public async Task SaveDownloadResults_OnNextDay_WritesOnlyChangedVersions()
    {
        // arrange
        var db = CreateDatabase();
        await db.SaveDownloadResults(Results(db, _day1, ("1.0.0", 4), ("1.1.0", 6)));

        // act
        var result = await db.SaveDownloadResults(Results(db, _day2, ("1.0.0", 4), ("1.1.0", 9), ("1.2.0", 1)));

        // assert
        Assert.AreEqual(2, result.GetValue().VersionsChanged);
        var day2 = db.PackageVersionSnapshots.Where(v => v.SnapshotDate == _day2).OrderBy(v => v.Version).ToArray();
        CollectionAssert.AreEqual(new[] { "1.1.0", "1.2.0" }, day2.Select(v => v.Version).ToArray());
        Assert.AreEqual(9, day2[0].Downloads);
        Assert.AreEqual(4, db.PackageVersionSnapshots.Count());
        Assert.AreEqual(0, result.GetValue().Unchanged);
    }

    [TestMethod]
    public async Task SaveDownloadResults_WithSameTotalAsPreviousDay_CountsItUnchanged()
    {
        // arrange
        var db = CreateDatabase();
        await db.SaveDownloadResults(Results(db, _day1, ("1.0.0", 4), ("1.1.0", 6)));

        // act
        var result = await db.SaveDownloadResults(Results(db, _day2, ("1.0.0", 4), ("1.1.0", 6)));

        // assert
        Assert.AreEqual(1, result.GetValue().Unchanged);
        Assert.AreEqual(0, result.GetValue().VersionsChanged);
    }

    [TestMethod]
    public async Task SaveDownloadResults_RerunOnSameDay_UpdatesOnlyChangedRows()
    {
        // arrange
        var db = CreateDatabase();
        await db.SaveDownloadResults(Results(db, _day1, ("1.0.0", 4), ("1.1.0", 6)));

        // act
        var result = await db.SaveDownloadResults(Results(db, _day1, ("1.0.0", 4), ("1.1.0", 7)));

        // assert
        Assert.AreEqual(1, result.GetValue().VersionsChanged);
        Assert.AreEqual(2, db.PackageVersionSnapshots.Count());
        Assert.AreEqual(7, db.PackageVersionSnapshots.Single(v => v.Version == "1.1.0").Downloads);
    }

    [TestMethod]
    public async Task SaveDownloadResults_WithVersionMissingOrInOtherCase_KeepsHistory()
    {
        // arrange
        var db = CreateDatabase();
        await db.SaveDownloadResults(Results(db, _day1, ("1.0.0-Beta", 3), ("1.0.0", 4)));

        // act
        var result = await db.SaveDownloadResults(Results(db, _day2, ("1.0.0-beta", 3)));

        // assert
        Assert.AreEqual(0, result.GetValue().VersionsChanged);
        Assert.AreEqual(2, db.PackageVersionSnapshots.Count());
        Assert.AreEqual(2, db.PackageVersionSnapshots.Count(v => v.SnapshotDate == _day1));
    }

    private static AppDbContext CreateDatabase() =>
        InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [TestPackage.Create("Pkg", 1)]);

    private static DownloadResults Results(
        AppDbContext db,
        DateOnly date,
        params (string Version, long Downloads)[] versions)
    {
        var package = db.TrackedPackages.Single();
        var snapshot = PackageSnapshotEntity.Create(versions.Sum(v => v.Downloads), package, date);
        return new DownloadResults([snapshot], [])
        {
            Versions = new Dictionary<TrackedPackageEntity, VersionDownloads[]>
            {
                [package] = [.. versions.Select(v => new VersionDownloads(v.Version, v.Downloads))]
            }
        };
    }
}
