using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Domain.Trends;

[TestClass]
public class DownloadTrendCalculatorTests
{
    [TestMethod]
    public void ForPackage_WithPlanExample_ReturnsGainPreviousGainAndChange()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 10, 1_000), Point(12, 17, 1_095), Point(12, 24, 1_229)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Week);

        // assert
        Assert.AreEqual(Point(12, 24, 1_229), result.Latest);
        Assert.AreEqual(new Gain(134, Date(12, 17), Date(12, 24), true), result.Gain);
        Assert.AreEqual(new Gain(95, Date(12, 10), Date(12, 17), true), result.PreviousGain);
        Assert.AreEqual(39.0 / 95, result.Change!.Value, 1e-9);
    }

    [TestMethod]
    public void ForPackage_WithNoPoints_ReturnsEmptyTrend()
    {
        // arrange

        // act
        var result = DownloadTrendCalculator.ForPackage([], Date(12, 24), TrendPeriod.Week);

        // assert
        Assert.AreEqual(new PackageTrend(null, null, null, null), result);
    }

    [TestMethod]
    public void ForPackage_WithReportDateBeforeAllPoints_ReturnsEmptyTrend()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 20, 10), Point(12, 21, 12)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 19), TrendPeriod.Day);

        // assert
        Assert.AreEqual(new PackageTrend(null, null, null, null), result);
    }

    [TestMethod]
    public void ForPackage_WithOnlyFirstDay_ReturnsLatestWithoutGain()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 24, 500)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Day);

        // assert
        Assert.AreEqual(new PackageTrend(Point(12, 24, 500), null, null, null), result);
    }

    [TestMethod]
    public void ForPackage_WithReportDateAfterLatest_MeasuresFromLatest()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 20, 10), Point(12, 21, 15), Point(12, 30, 99)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Day);

        // assert
        Assert.AreEqual(Point(12, 21, 15), result.Latest);
        Assert.AreEqual(new Gain(5, Date(12, 20), Date(12, 21), true), result.Gain);
    }

    [TestMethod]
    public void ForPackage_WithMissedDays_ReturnsInexactGains()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 8, 900), Point(12, 15, 1_000), Point(12, 24, 1_200)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Week);

        // assert
        Assert.AreEqual(new Gain(200, Date(12, 15), Date(12, 24), false), result.Gain);
        Assert.AreEqual(new Gain(100, Date(12, 8), Date(12, 15), false), result.PreviousGain);
        Assert.AreEqual(1.0, result.Change!.Value, 1e-9);
    }

    [TestMethod]
    public void ForPackage_WithGapLongerThanTwoPeriods_ReturnsGainWithoutPreviousGain()
    {
        // arrange
        DownloadPoint[] points = [Point(11, 1, 100), Point(12, 5, 400), Point(12, 24, 500)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Week);

        // assert
        Assert.AreEqual(new Gain(100, Date(12, 5), Date(12, 24), false), result.Gain);
        Assert.IsNull(result.PreviousGain);
        Assert.IsNull(result.Change);
    }

    [TestMethod]
    public void ForPackage_WithNoPointBeforeBaseline_ReturnsGainWithoutPreviousGain()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 23, 100), Point(12, 24, 110)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Day);

        // assert
        var gain = new Gain(10, Date(12, 23), Date(12, 24), true);
        Assert.AreEqual(new PackageTrend(Point(12, 24, 110), gain, null, null), result);
    }

    [TestMethod]
    public void ForPackage_WithDecrease_KeepsNegativeGainAndChange()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 22, 100), Point(12, 23, 120), Point(12, 24, 110)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Day);

        // assert
        Assert.AreEqual(-10, result.Gain!.Value);
        Assert.AreEqual(20, result.PreviousGain!.Value);
        Assert.AreEqual(-1.5, result.Change!.Value, 1e-9);
    }

    [TestMethod]
    public void ForPackage_WithZeroPreviousGain_ReturnsNoChange()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 22, 100), Point(12, 23, 100), Point(12, 24, 110)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Day);

        // assert
        Assert.AreEqual(0, result.PreviousGain!.Value);
        Assert.IsNull(result.Change);
    }

    [TestMethod]
    public void ForPackage_WithNegativePreviousGain_ReturnsNoChange()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 22, 100), Point(12, 23, 90), Point(12, 24, 110)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, Date(12, 24), TrendPeriod.Day);

        // assert
        Assert.AreEqual(-10, result.PreviousGain!.Value);
        Assert.IsNull(result.Change);
    }

    [TestMethod]
    public void ForPackage_WithUnsortedPoints_ReturnsSameTrendAsSorted()
    {
        // arrange
        DownloadPoint[] sorted = [Point(12, 10, 1_000), Point(12, 17, 1_095), Point(12, 24, 1_229)];
        DownloadPoint[] unsorted = [sorted[2], sorted[0], sorted[1]];

        // act
        var result = DownloadTrendCalculator.ForPackage(unsorted, Date(12, 24), TrendPeriod.Week);

        // assert
        Assert.AreEqual(DownloadTrendCalculator.ForPackage(sorted, Date(12, 24), TrendPeriod.Week), result);
    }

    [TestMethod]
    public void ForPackage_WithMonthEnds_AnchorsBothPeriodsOnLatestDate()
    {
        // arrange
        DownloadPoint[] points = [Point(2027, 1, 31, 100), Point(2027, 2, 28, 150), Point(2027, 3, 31, 230)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, new(2027, 3, 31), TrendPeriod.Month);

        // assert
        Assert.AreEqual(new Gain(80, new(2027, 2, 28), new(2027, 3, 31), true), result.Gain);
        Assert.AreEqual(new Gain(50, new(2027, 1, 31), new(2027, 2, 28), true), result.PreviousGain);
        Assert.AreEqual(0.6, result.Change!.Value, 1e-9);
    }

    [TestMethod]
    public void ForPackage_WithLeapDay_StepsBackToFebruary28()
    {
        // arrange
        DownloadPoint[] points = [Point(2027, 2, 28, 100), Point(2028, 2, 29, 900)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, new(2028, 2, 29), TrendPeriod.Year);

        // assert
        Assert.AreEqual(new Gain(800, new(2027, 2, 28), new(2028, 2, 29), true), result.Gain);
    }

    [TestMethod]
    public void ForPackage_AcrossYearBoundary_StepsBackToDecember31()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 31, 100), Point(2027, 1, 1, 104)];

        // act
        var result = DownloadTrendCalculator.ForPackage(points, new(2027, 1, 1), TrendPeriod.Day);

        // assert
        Assert.AreEqual(new Gain(4, Date(12, 31), new(2027, 1, 1), true), result.Gain);
    }

    [TestMethod]
    public void ForPortfolio_WithMixedTrends_SumsLatestAndGainsAndCountsLeftOut()
    {
        // arrange
        PackageTrend[] trends =
        [
            new(Point(12, 24, 1_000), new Gain(30, Date(12, 23), Date(12, 24), true), null, null),
            new(Point(12, 20, 500), new Gain(-5, Date(12, 19), Date(12, 20), true), null, null),
            new(Point(12, 24, 70), null, null, null),
            new(null, null, null, null),
        ];

        // act
        var result = DownloadTrendCalculator.ForPortfolio(trends);

        // assert
        Assert.AreEqual(new PortfolioTrend(1_570, 25, 2, 4), result);
    }

    [TestMethod]
    public void ForPortfolio_WithNoTrends_ReturnsZeros()
    {
        // arrange

        // act
        var result = DownloadTrendCalculator.ForPortfolio([]);

        // assert
        Assert.AreEqual(new PortfolioTrend(0, 0, 0, 0), result);
    }

    [TestMethod]
    public void GainSeries_WithDailyPoints_ReturnsGainPerCellOldestFirst()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 21, 10), Point(12, 22, 13), Point(12, 23, 20), Point(12, 24, 21)];

        // act
        var result = DownloadTrendCalculator.GainSeries(points, Date(12, 24), 3, TrendPeriod.Day);

        // assert
        CollectionAssert.AreEqual(new long?[] { 3, 7, 1 }, result);
    }

    [TestMethod]
    public void GainSeries_WithMissingDayAndNoFirstBaseline_ReturnsNullCells()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 21, 10), Point(12, 22, 13), Point(12, 24, 21)];

        // act
        var result = DownloadTrendCalculator.GainSeries(points, Date(12, 24), 4, TrendPeriod.Day);

        // assert
        CollectionAssert.AreEqual(new long?[] { null, 3, null, 8 }, result);
    }

    [TestMethod]
    public void GainSeries_WithWeeklyCellsAndMissedBoundaryDay_UsesNewestPointBeforeBoundary()
    {
        // arrange
        DownloadPoint[] points = [Point(12, 9, 100), Point(12, 16, 150), Point(12, 23, 190)];

        // act
        var result = DownloadTrendCalculator.GainSeries(points, Date(12, 24), 2, TrendPeriod.Week);

        // assert
        CollectionAssert.AreEqual(new long?[] { 50, 40 }, result);
    }

    [TestMethod]
    public void GainSeries_WithMonthlyCells_AnchorsCellsOnEndDate()
    {
        // arrange
        DownloadPoint[] points = [Point(2027, 1, 31, 100), Point(2027, 2, 28, 150), Point(2027, 3, 31, 230)];

        // act
        var result = DownloadTrendCalculator.GainSeries(points, new(2027, 3, 31), 2, TrendPeriod.Month);

        // assert
        CollectionAssert.AreEqual(new long?[] { 50, 80 }, result);
    }

    [TestMethod]
    public void GainSeries_WithNoPoints_ReturnsAllNulls()
    {
        // arrange

        // act
        var result = DownloadTrendCalculator.GainSeries([], Date(12, 24), 2, TrendPeriod.Year);

        // assert
        CollectionAssert.AreEqual(new long?[] { null, null }, result);
    }

    private static DateOnly Date(int month, int day) => new(2026, month, day);

    private static DownloadPoint Point(int month, int day, long downloads) => new(Date(month, day), downloads);

    private static DownloadPoint Point(int year, int month, int day, long downloads) =>
        new(new DateOnly(year, month, day), downloads);
}
