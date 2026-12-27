using D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;
using Spectre.Console;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers.Rendering;

[TestClass]
public class SparklineTests
{
    [TestMethod]
    public void ToText_WithRisingValues_ScalesFromZeroToMax()
    {
        // arrange
        long?[] values = [0, 1, 2, 3, 4, 5, 6, 7];

        // act
        var result = Sparkline.ToText(values, unicode: true);

        // assert
        Assert.AreEqual("▁▂▃▄▅▆▇█", result);
    }

    [TestMethod]
    public void ToText_WithPositiveValues_KeepsZeroAsBottom()
    {
        // arrange
        long?[] values = [10, 20];

        // act
        var result = Sparkline.ToText(values, unicode: true);

        // assert
        Assert.AreEqual("▅█", result);
    }

    [TestMethod]
    public void ToText_WithMissingValues_DrawsMissingMarker()
    {
        // arrange
        long?[] values = [null, 0, null, 14];

        // act
        var result = Sparkline.ToText(values, unicode: true);

        // assert
        Assert.AreEqual("·▁·█", result);
    }

    [TestMethod]
    public void ToText_WithFlatValues_DrawsLowestBar()
    {
        // arrange
        long?[] values = [0, 0, 0];

        // act
        var result = Sparkline.ToText(values, unicode: true);

        // assert
        Assert.AreEqual("▁▁▁", result);
    }

    [TestMethod]
    public void ToText_WithNegativeValue_ScalesFromSmallestValue()
    {
        // arrange
        long?[] values = [-7, 0, 7];

        // act
        var result = Sparkline.ToText(values, unicode: true);

        // assert
        Assert.AreEqual("▁▅█", result);
    }

    [TestMethod]
    public void ToText_WithNoValues_DrawsOnlyMissingMarkers()
    {
        // arrange
        long?[] values = [null, null];

        // act
        var unicode = Sparkline.ToText(values, unicode: true);
        var ascii = Sparkline.ToText(values, unicode: false);

        // assert
        Assert.AreEqual("··", unicode);
        Assert.AreEqual("  ", ascii);
    }

    [TestMethod]
    public void ToText_WithoutUnicode_UsesAsciiRamp()
    {
        // arrange
        long?[] values = [0, 1, 2, null, 4, 5, 6];

        // act
        var result = Sparkline.ToText(values, unicode: false);

        // assert
        Assert.AreEqual("_.- +*#", result);
    }

    [TestMethod]
    public void Render_WithUnicodeConsole_WritesSparkline()
    {
        // arrange
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = true;

        // act
        console.Write(new Sparkline([0, null, 7]));

        // assert
        Assert.AreEqual("▁·█", console.Output.TrimEnd());
    }

    [TestMethod]
    public void Render_WithNarrowConsole_KeepsNewestCells()
    {
        // arrange
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = false;
        console.Profile.Width = 2;

        // act
        console.Write(new Sparkline([0, 3, 6]));

        // assert
        Assert.AreEqual("=#", console.Output.TrimEnd());
    }

    [TestMethod]
    public void Render_InTableCell_MeasuresToValueCount()
    {
        // arrange
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = false;
        var table = new Table().AddColumn("Trend").AddRow(new Sparkline([0, 1, 2, 3, 4, 5, 6]));

        // act
        console.Write(table);

        // assert
        StringAssert.Contains(console.Output, "_.-=+*#");
    }
}
