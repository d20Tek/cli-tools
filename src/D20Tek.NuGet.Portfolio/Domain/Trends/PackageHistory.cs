namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public sealed record PackageHistory(string PackageId, DownloadPoint[] Points);
