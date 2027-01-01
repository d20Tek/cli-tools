using D20Tek.NuGet.Portfolio.Abstractions;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal class MappedNuGetSearchClient(
    Dictionary<string, long> downloads,
    Dictionary<string, string[]>? ownerPackages = null,
    Dictionary<string, VersionDownloads[]>? versions = null) : INuGetSearchClient
{
    private readonly Dictionary<string, long> _downloads = downloads;
    private readonly Dictionary<string, string[]> _ownerPackages = ownerPackages ?? [];
    private readonly Dictionary<string, VersionDownloads[]> _versions = versions ?? [];

    public List<string> PackageRequests { get; } = [];

    public List<string> OwnerRequests { get; } = [];

    public DateTimeOffset? DownloadsUpdated { get; init; }

    public Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default)
    {
        PackageRequests.Add(packageId);
        return Task.FromResult(_downloads.TryGetValue(packageId, out var count)
            ? Result<NuGetPackageDownloads>.Success(new(packageId, [], count, VersionsOf(packageId)))
            : Result<NuGetPackageDownloads>.Failure(
                Error.NotFound("Package.NotFound", $"Package with id={packageId} not found.")));
    }

    public Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default)
    {
        OwnerRequests.Add(owner);
        var (name, ids) = _ownerPackages.FirstOrDefault(o => o.Key.Equals(owner, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(Result<NuGetPackageDownloads[]>.Success(
            [.. (ids ?? []).Select(id => new NuGetPackageDownloads(id, [name], _downloads[id], VersionsOf(id)))]));
    }

    public Task<DateTimeOffset?> GetDownloadsUpdatedAsync(CancellationToken token = default) =>
        Task.FromResult(DownloadsUpdated);

    private VersionDownloads[] VersionsOf(string packageId) =>
        _versions.TryGetValue(packageId, out var found) ? found : [];
}
