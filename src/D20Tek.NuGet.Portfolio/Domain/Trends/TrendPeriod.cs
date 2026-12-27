namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record TrendPeriod(string Name, Func<DateOnly, int, DateOnly> StepBack)
{
    public static readonly TrendPeriod Day = new("day", (d, n) => d.AddDays(-n));

    public static readonly TrendPeriod Week = new("week", (d, n) => d.AddDays(-7 * n));

    public static readonly TrendPeriod Month = new("month", (d, n) => d.AddMonths(-n));

    public static readonly TrendPeriod Year = new("year", (d, n) => d.AddYears(-n));
}
