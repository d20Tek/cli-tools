using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Domain.Trends;

[TestClass]
public class TrendRecordsTests
{
    private static readonly DateOnly _from = new(2026, 12, 17);
    private static readonly DateOnly _to = new(2026, 12, 24);

    [TestMethod]
    public void Gain_Constructor_SetsAllProperties()
    {
        // arrange

        // act
        var gain = new Gain(134, _from, _to, true);

        // assert
        Assert.AreEqual(134, gain.Value);
        Assert.AreEqual(_from, gain.From);
        Assert.AreEqual(_to, gain.To);
        Assert.IsTrue(gain.IsExact);
    }

    [TestMethod]
    public void Gain_With_ChangesAllProperties()
    {
        // arrange
        var gain = new Gain(134, _from, _to, true);

        // act
        var result = gain with { Value = 5, From = _to, To = _to.AddDays(1), IsExact = false };

        // assert
        Assert.AreNotSame(gain, result);
        Assert.AreEqual(new Gain(5, _to, _to.AddDays(1), false), result);
    }

    [TestMethod]
    public void Gain_Equality_ComparesValues()
    {
        // arrange
        var gain = new Gain(134, _from, _to, true);

        // act - assert
        Assert.AreEqual(new Gain(134, _from, _to, true), gain);
        Assert.AreNotEqual(new Gain(134, _from, _to, false), gain);
    }

    [TestMethod]
    public void PackageTrend_ConstructorAndWith_SetAllProperties()
    {
        // arrange
        var latest = new DownloadPoint(_to, 1_229);
        var gain = new Gain(134, _from, _to, true);
        var previous = new Gain(95, _from.AddDays(-7), _from, true);

        // act
        var trend = new PackageTrend(latest, gain, previous, 0.41);
        var changed = trend with { Latest = null, Gain = null, PreviousGain = null, Change = null };

        // assert
        Assert.AreEqual(latest, trend.Latest);
        Assert.AreEqual(gain, trend.Gain);
        Assert.AreEqual(previous, trend.PreviousGain);
        Assert.AreEqual(0.41, trend.Change);
        Assert.AreNotSame(trend, changed);
        Assert.AreEqual(new PackageTrend(null, null, null, null), changed);
        Assert.AreNotEqual(trend, changed);
    }

    [TestMethod]
    public void PortfolioTrend_ConstructorAndWith_SetAllProperties()
    {
        // arrange

        // act
        var trend = new PortfolioTrend(1_570, 25, 2, 4);
        var changed = trend with { Total = 1, Gain = 2, PackagesLeftOut = 3, PackageCount = 4 };

        // assert
        Assert.AreEqual(1_570, trend.Total);
        Assert.AreEqual(25, trend.Gain);
        Assert.AreEqual(2, trend.PackagesLeftOut);
        Assert.AreEqual(4, trend.PackageCount);
        Assert.AreNotSame(trend, changed);
        Assert.AreEqual(new PortfolioTrend(1, 2, 3, 4), changed);
        Assert.AreNotEqual(trend, changed);
    }

    [TestMethod]
    public void DownloadPoint_ConstructorAndWith_SetAllProperties()
    {
        // arrange

        // act
        var point = new DownloadPoint(_to, 10);
        var changed = point with { Date = _from, Downloads = 0 };

        // assert
        Assert.AreEqual(_to, point.Date);
        Assert.AreEqual(10, point.Downloads);
        Assert.AreNotSame(point, changed);
        Assert.AreEqual(new DownloadPoint(_from, 0), changed);
        Assert.AreNotEqual(point, changed);
    }

    [TestMethod]
    public void PackageHistory_ConstructorAndWith_SetAllProperties()
    {
        // arrange
        DownloadPoint[] points = [new(_to, 10)];

        // act
        var history = new PackageHistory("Pkg", points);
        var changed = history with { PackageId = "Other", Points = [] };

        // assert
        Assert.AreEqual("Pkg", history.PackageId);
        Assert.AreSame(points, history.Points);
        Assert.AreNotSame(history, changed);
        Assert.AreEqual("Other", changed.PackageId);
        Assert.IsEmpty(changed.Points);
        Assert.AreNotEqual(history, changed);
    }

    [TestMethod]
    public void TrendPeriod_StepBack_MovesBackByCount()
    {
        // arrange
        var date = new DateOnly(2027, 3, 31);

        // act - assert
        Assert.AreEqual(new DateOnly(2027, 3, 29), TrendPeriod.Day.StepBack(date, 2));
        Assert.AreEqual(new DateOnly(2027, 3, 17), TrendPeriod.Week.StepBack(date, 2));
        Assert.AreEqual(new DateOnly(2027, 1, 31), TrendPeriod.Month.StepBack(date, 2));
        Assert.AreEqual(new DateOnly(2025, 3, 31), TrendPeriod.Year.StepBack(date, 2));
        Assert.AreEqual("month", TrendPeriod.Month.Name);
    }

    [TestMethod]
    public void ToDownloadPoints_WithSnapshots_MapsDateAndDownloads()
    {
        // arrange
        var pkg = TestPackage.Create("Pkg");
        PackageSnapshotEntity[] snapshots =
            [PackageSnapshotEntity.Create(10, pkg, _from), PackageSnapshotEntity.Create(0, pkg, _to)];

        // act
        var result = snapshots.ToDownloadPoints();

        // assert
        CollectionAssert.AreEqual(new[] { new DownloadPoint(_from, 10), new DownloadPoint(_to, 0) }, result);
    }
}
