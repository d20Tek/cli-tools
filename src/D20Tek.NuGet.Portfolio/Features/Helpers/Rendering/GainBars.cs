using Spectre.Console.Rendering;

namespace D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;

internal static class GainBars
{
    public const int MaxLabelWidth = 32;
    public const int MaxChartWidth = 70;
    public const int AsciiBarWidth = 30;

    public static IRenderable Create(IReadOnlyList<(string Label, long Value)> items, int consoleWidth, bool unicode) =>
        unicode ? CreateBarChart(items, consoleWidth) : CreateAsciiBars(items);

    public static string ShortLabel(string label) =>
        label.Length <= MaxLabelWidth ? label : $"{label[..(MaxLabelWidth - 3)]}...";

    private static BarChart CreateBarChart(IReadOnlyList<(string Label, long Value)> items, int consoleWidth) =>
        new BarChart().Width(Math.Min(consoleWidth, MaxChartWidth))
                      .AddItems(items, i => new BarChartItem(ShortLabel(i.Label), i.Value, Color.Green));

    private static Grid CreateAsciiBars(IReadOnlyList<(string Label, long Value)> items)
    {
        var max = items.Max(i => i.Value);
        var grid = new Grid().AddColumn().AddColumn().AddColumn(new GridColumn().RightAligned());
        foreach (var (label, value) in items)
        {
            grid.AddRow(
                new Text(ShortLabel(label)),
                new Text(new string('#', Math.Max(1, (int)Math.Round((double)value / max * AsciiBarWidth)))),
                new Text(value.ToString("N0")));
        }

        return grid;
    }
}
