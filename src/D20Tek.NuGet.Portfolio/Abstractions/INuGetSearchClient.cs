namespace D20Tek.NuGet.Portfolio.Abstractions;

public sealed record VersionDownloads(string Version, long Downloads);

public sealed record NuGetPackageDownloads(string PackageId, string[] Owners, long Total, VersionDownloads[] Versions);

public interface INuGetSearchClient
{
    Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default);

    Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default);
}
