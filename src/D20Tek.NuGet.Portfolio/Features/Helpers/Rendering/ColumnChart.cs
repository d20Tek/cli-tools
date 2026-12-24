using Spectre.Console.Rendering;

namespace D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;

internal sealed class ColumnChart(
    IReadOnlyList<long?> values,
    int height = ColumnChart.DefaultHeight,
    string? startLabel = null,
    string? endLabel = null) : Renderable
{
    public const int DefaultHeight = 5;
    public const int NarrowColumnsAfter = 30;

    private sealed record Glyphs(char Block, char Missing, char Top, char Side, char Corner, char Line);

    private static readonly Glyphs _unicode = new('█', '·', '┤', '│', '┼', '─');
    private static readonly Glyphs _ascii = new('#', '.', '+', '|', '+', '-');

    private readonly IReadOnlyList<long?> _values = values;
    private readonly int _height = height;
    private readonly string? _startLabel = startLabel;
    private readonly string? _endLabel = endLabel;

    protected override Measurement Measure(RenderOptions options, int maxWidth)
    {
        var width = Math.Min(ToLines(options.Unicode).Max(l => l.Length), maxWidth);
        return new(width, width);
    }

    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth) =>
        ToLines(options.Unicode).SelectMany(l => new[] { new Segment(l), Segment.LineBreak });

    public string[] ToLines(bool unicode)
    {
        var glyphs = unicode ? _unicode : _ascii;
        var max = _values.OfType<long>().DefaultIfEmpty(0).Max();
        var top = Math.Max(max, 0).ToString("N0");
        var axisWidth = top.Length;
        var columnWidth = _values.Count > NarrowColumnsAfter ? 1 : 2;

        var lines = new List<string>();
        for (var level = _height; level >= 1; level--)
        {
            var label = level == _height ? top : "";
            var side = level == _height ? glyphs.Top : glyphs.Side;
            var cells = _values.Select(v => Pad(Level(v, max) >= level ? glyphs.Block : ' ', ' ', columnWidth));
            lines.Add($"{label.PadLeft(axisWidth)} {side}{string.Concat(cells)}".TrimEnd());
        }

        var baseline = _values.Select(v => Pad(v is null ? glyphs.Missing : glyphs.Line, glyphs.Line, columnWidth));
        lines.Add($"{"0".PadLeft(axisWidth)} {glyphs.Corner}{string.Concat(baseline)}");
        if (_startLabel is not null || _endLabel is not null)
            lines.Add(new string(' ', axisWidth + 2) + DateLabels(_values.Count * columnWidth));

        return [.. lines];
    }

    private int Level(long? value, long max) =>
        value is long v && v > 0 ? Math.Max(1, (int)Math.Round((double)v / max * _height)) : 0;

    private static string Pad(char cell, char fill, int width) => width == 1 ? $"{cell}" : $"{cell}{fill}";

    private string DateLabels(int width)
    {
        var start = _startLabel ?? "";
        var end = _endLabel ?? "";
        var gap = width - start.Length - end.Length;
        return gap > 0 ? $"{start}{new string(' ', gap)}{end}" : $"{start} {end}".Trim();
    }
}
