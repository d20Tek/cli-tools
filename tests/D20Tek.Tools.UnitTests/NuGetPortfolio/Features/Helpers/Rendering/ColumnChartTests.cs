using D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;
using Spectre.Console;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers.Rendering;

[TestClass]
public class ColumnChartTests
{
    [TestMethod]
    public void ToLines_WithGainsMissingAndNegative_DrawsColumnsAndBaseline()
    {
        // arrange
        var chart = new ColumnChart([1, null, 4, -2], height: 4);

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        CollectionAssert.AreEqual(
            new[] { "4 ┤    █", "  │    █", "  │    █", "  │█   █", "0 ┼──·─────" },
            lines);
    }

    [TestMethod]
    public void ToLines_WithoutUnicode_UsesAsciiGlyphs()
    {
        // arrange
        var chart = new ColumnChart([null, 2], height: 2);

        // act
        var lines = chart.ToLines(unicode: false);

        // assert
        CollectionAssert.AreEqual(new[] { "2 +  #", "  |  #", "0 +.---" }, lines);
    }

    [TestMethod]
    public void ToLines_WithLargeMax_FormatsAxisLabelAndPadsZero()
    {
        // arrange
        var chart = new ColumnChart([1_200, 600], height: 2);

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        var top = 1_200.ToString("N0");
        Assert.AreEqual($"{top} ┤█", lines[0]);
        Assert.AreEqual($"{"0".PadLeft(top.Length)} ┼────", lines[^1]);
    }

    [TestMethod]
    public void ToLines_WithManyValues_UsesNarrowColumns()
    {
        // arrange
        var values = Enumerable.Range(0, ColumnChart.NarrowColumnsAfter + 1).Select(i => (long?)1).ToArray();
        var chart = new ColumnChart(values, height: 1);

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        Assert.AreEqual("1 ┤" + new string('█', values.Length), lines[0]);
        Assert.AreEqual("0 ┼" + new string('─', values.Length), lines[1]);
    }

    [TestMethod]
    public void ToLines_WithNoGains_DrawsEmptyChartAtZero()
    {
        // arrange
        var chart = new ColumnChart([null, 0], height: 2);

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        CollectionAssert.AreEqual(new[] { "0 ┤", "  │", "0 ┼·───" }, lines);
    }

    [TestMethod]
    public void ToLines_WithSmallValue_DrawsAtLeastOneBlock()
    {
        // arrange
        var chart = new ColumnChart([1, 100], height: 5);

        // act
        var lines = chart.ToLines(unicode: false);

        // assert
        Assert.AreEqual("    |# #", lines[4]);
    }

    [TestMethod]
    public void ToLines_WithDateLabels_AlignsThemUnderColumns()
    {
        // arrange
        var chart = new ColumnChart([1, 2, 3], height: 1, startLabel: "a", endLabel: "b");

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        Assert.AreEqual("   a    b", lines[^1]);
    }

    [TestMethod]
    public void ToLines_WithLabelsWiderThanChart_SeparatesThemBySpace()
    {
        // arrange
        var chart = new ColumnChart([1], height: 1, startLabel: "12/11", endLabel: "12/24");

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        Assert.AreEqual("   12/11 12/24", lines[^1]);
    }

    [TestMethod]
    [DataRow("a", null, "   a")]
    [DataRow(null, "b", "        b")]
    public void ToLines_WithOneDateLabel_DrawsIt(string? start, string? end, string expected)
    {
        // arrange
        var chart = new ColumnChart([1, 2, 3], height: 1, startLabel: start, endLabel: end);

        // act
        var lines = chart.ToLines(unicode: true);

        // assert
        Assert.AreEqual(expected, lines[^1].TrimEnd());
    }

    [TestMethod]
    public void Render_WithConsole_WritesEachLine()
    {
        // arrange
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = false;

        // act
        console.Write(new ColumnChart([2], height: 1));

        // assert
        var lines = console.Output.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToArray();
        CollectionAssert.AreEqual(new[] { "2 +#", "0 +--" }, lines);
    }

    [TestMethod]
    public void Render_InNarrowTableCell_MeasuresToChartWidth()
    {
        // arrange
        var console = new TestConsole();
        console.Profile.Capabilities.Unicode = false;
        console.Profile.Width = 12;
        var table = new Table().AddColumn("Gains").AddRow(new ColumnChart([1, 2, 3, 4, 5, 6], height: 1));

        // act
        console.Write(table);

        // assert
        Assert.IsFalse(string.IsNullOrWhiteSpace(console.Output));
    }
}
