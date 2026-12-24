using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Domain.Trends;

[TestClass]
public class VersionTrendCalculatorExceptionTests
{
    [TestMethod]
    public void TopWithOther_WithZeroCount_ThrowsException()
    {
        // arrange
        VersionGain[] gains = [new("1.0", 1)];

        // act - assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            [ExcludeFromCodeCoverage] () => VersionTrendCalculator.TopWithOther(gains, 0));
    }
}
