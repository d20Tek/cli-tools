namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public static class DownloadTrendCalculator
{
    public static PackageTrend ForPackage(IEnumerable<DownloadPoint> points, DateOnly reportDate, TrendPeriod period)
    {
        var sorted = SortNewestFirst(points);
        var latest = NewestOnOrBefore(sorted, reportDate);
        if (latest is null) return new(null, null, null, null);

        var target = period.StepBack(latest.Date, 1);
        var baseline = NewestOnOrBefore(sorted, target);
        if (baseline is null) return new(latest, null, null, null);

        var gain = CreateGain(baseline, latest, target);
        var previousTarget = period.StepBack(latest.Date, 2);
        var previousBaseline = baseline.Date > previousTarget ? NewestOnOrBefore(sorted, previousTarget) : null;
        var previousGain = previousBaseline is null ? null : CreateGain(previousBaseline, baseline, previousTarget);

        return new(latest, gain, previousGain, CalculateChange(gain, previousGain));
    }

    public static PortfolioTrend ForPortfolio(IEnumerable<PackageTrend> trends)
    {
        var all = trends.ToArray();
        return new(
            all.Sum(t => t.Latest?.Downloads ?? 0),
            all.Sum(t => t.Gain?.Value ?? 0),
            all.Count(t => t.Gain is null),
            all.Length);
    }

    public static long?[] GainSeries(IEnumerable<DownloadPoint> points, DateOnly end, int cells, TrendPeriod period)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cells, nameof(cells));

        var sorted = SortNewestFirst(points);
        return [.. Enumerable.Range(0, cells).Select(i => CellGain(sorted, end, cells - i, period))];
    }

    private static long? CellGain(DownloadPoint[] sorted, DateOnly end, int stepsBack, TrendPeriod period)
    {
        var cellStart = period.StepBack(end, stepsBack);
        var last = NewestOnOrBefore(sorted, period.StepBack(end, stepsBack - 1));
        var first = NewestOnOrBefore(sorted, cellStart);
        return last is not null && first is not null && last.Date > cellStart ? last.Downloads - first.Downloads : null;
    }

    private static DownloadPoint[] SortNewestFirst(IEnumerable<DownloadPoint> points) =>
        [.. points.OrderByDescending(p => p.Date)];

    private static DownloadPoint? NewestOnOrBefore(DownloadPoint[] sorted, DateOnly date) =>
        sorted.FirstOrDefault(p => p.Date <= date);

    private static Gain CreateGain(DownloadPoint from, DownloadPoint to, DateOnly target) =>
        new(to.Downloads - from.Downloads, from.Date, to.Date, from.Date == target);

    private static double? CalculateChange(Gain gain, Gain? previousGain) =>
        previousGain is { Value: > 0 } ? (double)(gain.Value - previousGain.Value) / previousGain.Value : null;
}
