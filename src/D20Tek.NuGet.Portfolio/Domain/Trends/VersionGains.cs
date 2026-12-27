namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record VersionGains(VersionGain[] Gains, DateOnly? HistoryStart, bool IsComplete);
