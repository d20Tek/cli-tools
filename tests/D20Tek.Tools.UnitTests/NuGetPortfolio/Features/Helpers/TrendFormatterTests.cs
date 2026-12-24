using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Helpers;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers;

[TestClass]
public class TrendFormatterTests
{
    private static readonly DateOnly _from = new(2026, 12, 17);
    private static readonly DateOnly _to = new(2026, 12, 24);

    [TestMethod]
    public void FormatTotal_WithLatest_ReturnsDownloads()
    {
        // arrange
        var latest = new DownloadPoint(_to, 12_345);

        // act
        var result = TrendFormatter.FormatTotal(latest);

        // assert
        Assert.AreEqual(12_345.ToString("N0"), result);
    }

    [TestMethod]
    public void FormatTotal_WithoutLatest_ReturnsMissing()
    {
        // arrange

        // act
        var result = TrendFormatter.FormatTotal(null);

        // assert
        Assert.AreEqual("-", result);
    }

    [TestMethod]
    public void FormatGain_WithExactGain_ReturnsSignedValue()
    {
        // arrange
        var gain = new Gain(134, _from, _to, true);

        // act
        var result = TrendFormatter.FormatGain(gain);

        // assert
        Assert.AreEqual("+134", result);
    }

    [TestMethod]
    public void FormatGain_WithInexactGain_ReturnsTildePrefix()
    {
        // arrange
        var gain = new Gain(134, _from, _to, false);

        // act
        var result = TrendFormatter.FormatGain(gain);

        // assert
        Assert.AreEqual("~+134", result);
    }

    [TestMethod]
    public void FormatGain_WithoutGain_ReturnsMissing()
    {
        // arrange

        // act
        var result = TrendFormatter.FormatGain(null);

        // assert
        Assert.AreEqual("-", result);
    }

    [TestMethod]
    public void FormatSigned_WithZeroAndNegative_ReturnsNoPlusSign()
    {
        // arrange

        // act
        var zero = TrendFormatter.FormatSigned(0);
        var negative = TrendFormatter.FormatSigned(-12);

        // assert
        Assert.AreEqual("0", zero);
        Assert.AreEqual((-12).ToString("N0"), negative);
    }

    [TestMethod]
    public void FormatPortfolioGain_WithSomeGains_ReturnsSignedSum()
    {
        // arrange
        var portfolio = new PortfolioTrend(500, 25, 1, 3);

        // act
        var exact = TrendFormatter.FormatPortfolioGain(portfolio);
        var inexact = TrendFormatter.FormatPortfolioGain(portfolio, inexact: true);

        // assert
        Assert.AreEqual("+25", exact);
        Assert.AreEqual("~+25", inexact);
    }

    [TestMethod]
    public void FormatPortfolioGain_WithAllPackagesLeftOut_ReturnsMissing()
    {
        // arrange
        var portfolio = new PortfolioTrend(500, 0, 3, 3);

        // act
        var result = TrendFormatter.FormatPortfolioGain(portfolio, inexact: true);

        // assert
        Assert.AreEqual("-", result);
    }

    [TestMethod]
    public void FormatChange_WithRise_ReturnsGreenUpArrow()
    {
        // arrange

        // act
        var unicode = TrendFormatter.FormatChange(0.41, unicode: true);
        var ascii = TrendFormatter.FormatChange(0.41, unicode: false);

        // assert
        Assert.AreEqual("[green]▲ 41%[/]", unicode);
        Assert.AreEqual("[green]^ 41%[/]", ascii);
    }

    [TestMethod]
    public void FormatChange_WithDrop_ReturnsRedDownArrow()
    {
        // arrange

        // act
        var unicode = TrendFormatter.FormatChange(-0.08, unicode: true);
        var ascii = TrendFormatter.FormatChange(-0.08, unicode: false);

        // assert
        Assert.AreEqual("[red]▼ 8%[/]", unicode);
        Assert.AreEqual("[red]v 8%[/]", ascii);
    }

    [TestMethod]
    public void FormatChange_WithNoChange_ReturnsEquals()
    {
        // arrange

        // act
        var result = TrendFormatter.FormatChange(0, unicode: true);

        // assert
        Assert.AreEqual("= 0%", result);
    }

    [TestMethod]
    public void FormatChange_WithoutChange_ReturnsMissing()
    {
        // arrange

        // act
        var result = TrendFormatter.FormatChange(null, unicode: true);

        // assert
        Assert.AreEqual("-", result);
    }
}
