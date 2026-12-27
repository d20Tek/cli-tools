using D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;
using Spectre.Console;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers.Rendering;

[TestClass]
public class GainBarsTests
{
    [TestMethod]
    public void Create_WithUnicode_ReturnsBarChart()
    {
        // arrange

        // act
        var result = GainBars.Create([("Alpha", 10)], 80, unicode: true);

        // assert
        Assert.IsInstanceOfType<BarChart>(result);
    }

    [TestMethod]
    public void Create_WithoutUnicode_DrawsHashBarsScaledToLargest()
    {
        // arrange
        var console = new TestConsole();

        // act
        console.Write(GainBars.Create([("Alpha", 10), ("Beta", 1)], 80, unicode: false));

        // assert
        StringAssert.Contains(console.Output, new string('#', GainBars.AsciiBarWidth));
        var betaLine = console.Output.Split('\n').Single(l => l.Contains("Beta"));
        Assert.AreEqual(3, betaLine.Count(c => c == '#'));
    }

    [TestMethod]
    public void ShortLabel_WithLongLabel_CutsWithEllipsis()
    {
        // arrange
        var label = new string('x', GainBars.MaxLabelWidth + 1);

        // act
        var result = GainBars.ShortLabel(label);

        // assert
        Assert.AreEqual(new string('x', GainBars.MaxLabelWidth - 3) + "...", result);
    }

    [TestMethod]
    public void ShortLabel_WithShortLabel_KeepsIt()
    {
        // arrange
        var label = new string('x', GainBars.MaxLabelWidth);

        // act
        var result = GainBars.ShortLabel(label);

        // assert
        Assert.AreEqual(label, result);
    }
}
