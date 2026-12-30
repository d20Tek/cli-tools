namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record VersionSummary(string Version, long Total, Gain? Day, Gain? Week, Gain? Month);
