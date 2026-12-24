namespace D20Tek.NuGet.Portfolio.Features.Export;

internal sealed record PackageDownloadRow(string PackageId, DateOnly Date, long Downloads);

internal sealed record VersionDownloadRow(string PackageId, string Version, DateOnly Date, long Downloads);
