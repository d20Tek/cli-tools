using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Snapshots;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Snapshots;

[TestClass]
public class TrendViewTests
{
    [TestMethod]
    public void Views_ShouldDefinePeriodsAndCells()
    {
        // arrange

        // act - assert
        Assert.AreEqual(new TrendView("week", "+7d", TrendPeriod.Week, 7, TrendPeriod.Day), TrendView.Week);
        Assert.AreEqual(new TrendView("month", "+1m", TrendPeriod.Month, 30, TrendPeriod.Day), TrendView.Month);
        Assert.AreEqual(new TrendView("year", "+1y", TrendPeriod.Year, 12, TrendPeriod.Month), TrendView.Year);
    }

    [TestMethod]
    public void With_ChangesAllProperties()
    {
        // arrange
        var view = TrendView.Week;

        // act
        var result = view with
        {
            Name = "day", GainHeader = "+1d", Period = TrendPeriod.Day, Cells = 1, CellPeriod = TrendPeriod.Year
        };

        // assert
        Assert.AreNotSame(view, result);
        Assert.AreEqual("day", result.Name);
        Assert.AreEqual("+1d", result.GainHeader);
        Assert.AreEqual(TrendPeriod.Day, result.Period);
        Assert.AreEqual(1, result.Cells);
        Assert.AreEqual(TrendPeriod.Year, result.CellPeriod);
        Assert.AreNotEqual(view, result);
    }
}
