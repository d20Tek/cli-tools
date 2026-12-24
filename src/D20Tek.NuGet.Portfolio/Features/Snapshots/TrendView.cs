using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.NuGet.Portfolio.Features.Snapshots;

internal sealed record TrendView(string Name, string GainHeader, TrendPeriod Period, int Cells, TrendPeriod CellPeriod)
{
    public static readonly TrendView Week = new("week", "+7d", TrendPeriod.Week, 7, TrendPeriod.Day);

    public static readonly TrendView Month = new("month", "+1m", TrendPeriod.Month, 30, TrendPeriod.Day);

    public static readonly TrendView Year = new("year", "+1y", TrendPeriod.Year, 12, TrendPeriod.Month);
}
