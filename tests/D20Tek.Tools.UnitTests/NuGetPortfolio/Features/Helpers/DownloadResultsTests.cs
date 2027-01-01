using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers;

[TestClass]
public class DownloadResultsTests
{
    private static readonly DateTime _now = new(2027, 1, 1, 12, 10, 0);

    [TestMethod]
    [DataRow(2, false, DisplayName = "Two hours old")]
    [DataRow(24, false, DisplayName = "Exactly a day old")]
    [DataRow(25, true, DisplayName = "More than a day old")]
    public void IsStale_WithDataAsOf_ComparesItsAge(int hoursOld, bool expected)
    {
        // arrange
        var results = Results(2) with { DataAsOf = _now.AddHours(-hoursOld), Unchanged = 2 };

        // act
        var stale = results.IsStale(_now);

        // assert
        Assert.AreEqual(expected, stale);
    }

    [TestMethod]
    [DataRow(2, 2, true, DisplayName = "Every package unchanged")]
    [DataRow(2, 1, false, DisplayName = "One package changed")]
    [DataRow(0, 0, false, DisplayName = "Nothing saved")]
    public void IsStale_WithoutDataAsOf_ChecksForUnchangedPackages(int saved, int unchanged, bool expected)
    {
        // arrange
        var results = Results(saved) with { Unchanged = unchanged };

        // act
        var stale = results.IsStale(_now);

        // assert
        Assert.AreEqual(expected, stale);
    }

    [TestMethod]
    public void IsStale_BeforeSaving_IsFalse()
    {
        // arrange
        var results = Results(2);

        // act
        var stale = results.IsStale(_now);

        // assert
        Assert.IsFalse(stale);
        Assert.IsNull(results.Unchanged);
        Assert.IsNull(results.DataAsOf);
    }

    private static DownloadResults Results(int saved) =>
        new([.. Enumerable.Range(1, saved).Select(i => PackageSnapshotEntity.Create(i, TestPackage.Create($"P{i}")))],
            []);
}
