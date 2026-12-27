namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record VersionPoint(string Version, DateOnly Date, long Downloads);
