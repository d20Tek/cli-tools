using Spectre.Console.Rendering;

namespace D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;

internal sealed class Sparkline(IReadOnlyList<long?> values) : Renderable
{
    private const string UnicodeLevels = "▁▂▃▄▅▆▇█";
    private const char UnicodeMissing = '·';
    private const string AsciiLevels = "_.-=+*#";
    private const char AsciiMissing = ' ';

    private readonly IReadOnlyList<long?> _values = values;

    protected override Measurement Measure(RenderOptions options, int maxWidth) =>
        new(Math.Min(_values.Count, maxWidth), Math.Min(_values.Count, maxWidth));

    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        var text = ToText(_values, options.Unicode);
        return [new Segment(text[Math.Max(0, text.Length - maxWidth)..])];
    }

    public static string ToText(IReadOnlyList<long?> values, bool unicode)
    {
        var (levels, missing) = unicode ? (UnicodeLevels, UnicodeMissing) : (AsciiLevels, AsciiMissing);
        var present = values.OfType<long>().ToArray();
        if (present.Length == 0) return new string(missing, values.Count);

        var low = Math.Min(0, present.Min());
        var range = (double)(present.Max() - low);
        return new([.. values.Select(v => v is long x ? levels[ToLevel(x - low, range, levels.Length)] : missing)]);
    }

    private static int ToLevel(long offset, double range, int levelCount) =>
        range == 0 ? 0 : (int)Math.Round(offset / range * (levelCount - 1));
}
