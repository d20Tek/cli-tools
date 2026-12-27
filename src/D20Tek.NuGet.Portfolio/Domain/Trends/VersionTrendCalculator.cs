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

    public static VersionGain[] TopWithOther(VersionGain[] gains, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count, nameof(count));
        if (gains.Length <= count) return gains;

        return [.. gains.Take(count), new VersionGain(Other, gains.Skip(count).Sum(v => v.Gain))];
    }

    private static long CountOn(IEnumerable<VersionPoint> rows, DateOnly date) =>
        rows.Where(r => r.Date <= date).MaxBy(r => r.Date)?.Downloads ?? 0;
}
