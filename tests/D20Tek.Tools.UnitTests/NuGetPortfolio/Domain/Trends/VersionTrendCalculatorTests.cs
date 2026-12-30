using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Domain.Trends;

[TestClass]
public class VersionTrendCalculatorTests
{
    private static readonly DateOnly _end = new(2026, 12, 24);

    [TestMethod]
    public void ForWindow_WithCompleteHistory_CountsNewReleaseFromZero()
    {
        // arrange
        VersionPoint[] rows =
        [
            Row("1.0.0", 1, 100), Row("1.0.0", 20, 150),
            Row("2.0.0", 22, 30), Row("2.0.0", 24, 50),
        ];

        // act
        var result = VersionTrendCalculator.ForWindow(rows, _end, TrendPeriod.Week);

        // assert
        Assert.IsTrue(result.IsComplete);
        Assert.AreEqual(new DateOnly(2026, 12, 1), result.HistoryStart);
        CollectionAssert.AreEqual(new[] { new VersionGain("1.0.0", 50), new VersionGain("2.0.0", 50) }, result.Gains);
    }

    [TestMethod]
    public void ForWindow_WithUnchangedVersion_LeavesItOut()
    {
        // arrange
        VersionPoint[] rows = [Row("0.9.0", 1, 10), Row("1.0.0", 1, 100), Row("1.0.0", 23, 120)];

        // act
        var result = VersionTrendCalculator.ForWindow(rows, _end, TrendPeriod.Week);

        // assert
        CollectionAssert.AreEqual(new[] { new VersionGain("1.0.0", 20) }, result.Gains);
    }

    [TestMethod]
    public void ForWindow_WithHistoryStartingInWindow_MeasuresFromHistoryStart()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 23, 100), Row("1.0.0", 24, 105), Row("2.0.0", 24, 7)];

        // act
        var result = VersionTrendCalculator.ForWindow(rows, _end, TrendPeriod.Week);

        // assert
        Assert.IsFalse(result.IsComplete);
        Assert.AreEqual(new DateOnly(2026, 12, 23), result.HistoryStart);
        CollectionAssert.AreEqual(new[] { new VersionGain("2.0.0", 7), new VersionGain("1.0.0", 5) }, result.Gains);
    }

    [TestMethod]
    public void ForWindow_WithSparseRows_CarriesCountsForward()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 1, 100), Row("1.0.0", 10, 140), Row("1.0.0", 21, 160)];

        // act
        var result = VersionTrendCalculator.ForWindow(rows, _end, TrendPeriod.Week);

        // assert
        CollectionAssert.AreEqual(new[] { new VersionGain("1.0.0", 20) }, result.Gains);
    }

    [TestMethod]
    public void ForWindow_WithRowsAfterEnd_IgnoresThem()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 1, 100), Row("1.0.0", 20, 110), Row("1.0.0", 30, 500)];

        // act
        var result = VersionTrendCalculator.ForWindow(rows, _end, TrendPeriod.Week);

        // assert
        CollectionAssert.AreEqual(new[] { new VersionGain("1.0.0", 10) }, result.Gains);
    }

    [TestMethod]
    public void ForWindow_WithNoRowsByEnd_ReturnsNoHistory()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 30, 500)];

        // act
        var result = VersionTrendCalculator.ForWindow(rows, _end, TrendPeriod.Week);

        // assert
        Assert.IsEmpty(result.Gains);
        Assert.IsNull(result.HistoryStart);
        Assert.IsFalse(result.IsComplete);
    }

    [TestMethod]
    [ExcludeFromCodeCoverage]
    public void Summarize_WithCompleteHistory_ReturnsTotalsAndExactGainsNewestFirst()
    {
        // arrange
        VersionPoint[] rows =
        [
            new("1.0.0", new(2026, 11, 1), 100), new("1.0.0", new(2026, 11, 30), 300),
            Row("1.0.0", 20, 305), Row("1.0.0", 24, 310),
            Row("10.0.0-beta", 23, 5),
            Row("2.0.0", 10, 100), Row("2.0.0", 23, 120), Row("2.0.0", 24, 130),
        ];

        // act
        var result = VersionTrendCalculator.Summarize(rows, _end);

        // assert
        CollectionAssert.AreEqual(new[] { "10.0.0-beta", "2.0.0", "1.0.0" }, result.Select(v => v.Version).ToArray());
        AssertSummary(result[0], 5, 0, 5, 5);
        AssertSummary(result[1], 130, 10, 30, 130);
        AssertSummary(result[2], 310, 5, 10, 210);
        Assert.IsTrue(result.All(v => v.Day!.IsExact && v.Week!.IsExact && v.Month!.IsExact));
        Assert.AreEqual(new Gain(30, new(2026, 12, 17), _end, true), result[1].Week);
    }

    [TestMethod]
    public void Summarize_WithHistoryStartingInWindow_MeasuresFromHistoryStart()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 20, 100), Row("1.0.0", 23, 104), Row("1.0.0", 24, 110)];

        // act
        var result = VersionTrendCalculator.Summarize(rows, _end);

        // assert
        var summary = result.Single();
        Assert.AreEqual(new Gain(6, new(2026, 12, 23), _end, true), summary.Day);
        Assert.AreEqual(new Gain(10, new(2026, 12, 20), _end, false), summary.Week);
        Assert.AreEqual(new Gain(10, new(2026, 12, 20), _end, false), summary.Month);
    }

    [TestMethod]
    public void Summarize_WithHistoryStartingOnEnd_HasNoGains()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 24, 110), Row("1.0.0", 30, 500)];

        // act
        var result = VersionTrendCalculator.Summarize(rows, _end);

        // assert
        Assert.AreEqual(new VersionSummary("1.0.0", 110, null, null, null), result.Single());
    }

    [TestMethod]
    public void Summarize_WithNoRowsByEnd_ReturnsEmpty()
    {
        // arrange
        VersionPoint[] rows = [Row("1.0.0", 30, 500)];

        // act
        var result = VersionTrendCalculator.Summarize(rows, _end);

        // assert
        Assert.IsEmpty(result);
    }

    [TestMethod]
    public void VersionSummary_ConstructorWithAndEquality_Work()
    {
        // arrange
        var gain = new Gain(5, _end.AddDays(-1), _end, true);
        var summary = new VersionSummary("1.0.0", 10, gain, gain, gain);

        // act
        var changed = summary with { Version = "2.0.0", Total = 20, Day = null, Week = null, Month = null };

        // assert
        Assert.AreEqual("1.0.0", summary.Version);
        Assert.AreEqual(10, summary.Total);
        Assert.AreSame(gain, summary.Day);
        Assert.AreSame(gain, summary.Week);
        Assert.AreSame(gain, summary.Month);
        Assert.AreNotSame(summary, changed);
        Assert.AreEqual(new VersionSummary("2.0.0", 20, null, null, null), changed);
        Assert.AreEqual(new VersionSummary("1.0.0", 10, gain, gain, gain), summary);
        Assert.AreNotEqual(summary, changed);
    }

    [TestMethod]
    public void TopWithOther_WithMoreGainsThanCount_SumsTheRestAsOther()
    {
        // arrange
        VersionGain[] gains = [new("3.0", 50), new("2.0", 20), new("1.0", 5), new("0.9", 1)];

        // act
        var result = VersionTrendCalculator.TopWithOther(gains, 2);

        // assert
        CollectionAssert.AreEqual(
            new[] { new VersionGain("3.0", 50), new VersionGain("2.0", 20), new VersionGain("other", 6) },
            result);
    }

    [TestMethod]
    public void TopWithOther_WithFewerGainsThanCount_ReturnsGains()
    {
        // arrange
        VersionGain[] gains = [new("3.0", 50), new("2.0", 20)];

        // act
        var result = VersionTrendCalculator.TopWithOther(gains, 2);

        // assert
        Assert.AreSame(gains, result);
    }

    [TestMethod]
    public void VersionRecords_ConstructorAndWith_SetAllProperties()
    {
        // arrange
        var point = new VersionPoint("1.0.0", _end, 10);
        var gain = new VersionGain("1.0.0", 5);
        var gains = new VersionGains([gain], _end, true);

        // act
        var changedPoint = point with { Version = "2.0.0", Date = _end.AddDays(-1), Downloads = 0 };
        var changedGain = gain with { Version = "2.0.0", Gain = 1 };
        var changedGains = gains with { Gains = [], HistoryStart = null, IsComplete = false };

        // assert
        Assert.AreEqual(new VersionPoint("2.0.0", _end.AddDays(-1), 0), changedPoint);
        Assert.AreEqual(new VersionGain("2.0.0", 1), changedGain);
        Assert.IsEmpty(changedGains.Gains);
        Assert.IsNull(changedGains.HistoryStart);
        Assert.IsFalse(changedGains.IsComplete);
        Assert.AreNotEqual(point, changedPoint);
        Assert.AreNotEqual(gain, changedGain);
        Assert.AreNotEqual(gains, changedGains);
    }

    private static void AssertSummary(VersionSummary summary, long total, long day, long week, long month)
    {
        Assert.AreEqual(total, summary.Total);
        Assert.AreEqual(day, summary.Day!.Value);
        Assert.AreEqual(week, summary.Week!.Value);
        Assert.AreEqual(month, summary.Month!.Value);
    }

    private static VersionPoint Row(string version, int day, long downloads) =>
        new(version, new DateOnly(2026, 12, day), downloads);
}
