using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Domain.Trends;

[TestClass]
public class DownloadTrendCalculatorExceptionTests
{
    [TestMethod]
    public void GainSeries_WithZeroCells_ThrowsException()
    {
        // arrange
        var end = new DateOnly(2026, 12, 24);

        // act - assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            [ExcludeFromCodeCoverage] () => DownloadTrendCalculator.GainSeries([], end, 0, TrendPeriod.Day));
    }
}
