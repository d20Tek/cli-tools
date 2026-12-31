namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public static class VersionTrendCalculator
{
    public const string Other = "other";

    public static VersionGains ForWindow(IEnumerable<VersionPoint> rows, DateOnly end, TrendPeriod period)
    {
        var known = rows.Where(r => r.Date <= end).ToArray();
        if (known.Length == 0) return new([], null, false);

        var windowStart = period.StepBack(end, 1);
        var historyStart = known.Min(r => r.Date);
        var from = historyStart > windowStart ? historyStart : windowStart;

        var gains = known.GroupBy(r => r.Version, StringComparer.OrdinalIgnoreCase)
                         .Select(g => new VersionGain(g.Key, CountOn(g, end) - CountOn(g, from)))
                         .Where(v => v.Gain > 0)
                         .OrderByDescending(v => v.Gain)
                         .ThenBy(v => v.Version, StringComparer.OrdinalIgnoreCase)
                         .ToArray();

        return new(gains, historyStart, historyStart <= windowStart);
    }

    public static VersionSummary[] Summarize(IEnumerable<VersionPoint> rows, DateOnly end)
    {
        var known = rows.Where(r => r.Date <= end).ToArray();
        if (known.Length == 0) return [];

        var historyStart = known.Min(r => r.Date);
        return [.. known.GroupBy(r => r.Version, StringComparer.OrdinalIgnoreCase)
                        .Select(g => new VersionSummary(
                            g.Key,
                            CountOn(g, end),
                            GainFor(g, end, historyStart, TrendPeriod.Day),
                            GainFor(g, end, historyStart, TrendPeriod.Week),
                            GainFor(g, end, historyStart, TrendPeriod.Month)))
                        .OrderByDescending(v => v.Version, VersionComparer.Instance)];
    }

    public static VersionGain[] TopWithOther(VersionGain[] gains, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count, nameof(count));
        if (gains.Length <= count) return gains;

        return [.. gains.Take(count), new VersionGain(Other, gains.Skip(count).Sum(v => v.Gain))];
    }

    // rows are sparse, so a version first seen after the window starts counts from zero. When version history
    // starts inside the window, the gain runs from that start and is not exact.
    private static Gain? GainFor(
        IEnumerable<VersionPoint> rows,
        DateOnly end,
        DateOnly historyStart,
        TrendPeriod period)
    {
        if (historyStart >= end) return null;

        var windowStart = period.StepBack(end, 1);
        var from = historyStart > windowStart ? historyStart : windowStart;
        return new(CountOn(rows, end) - CountOn(rows, from), from, end, historyStart <= windowStart);
    }

    private static long CountOn(IEnumerable<VersionPoint> rows, DateOnly date) =>
        rows.Where(r => r.Date <= date).MaxBy(r => r.Date)?.Downloads ?? 0;
}
