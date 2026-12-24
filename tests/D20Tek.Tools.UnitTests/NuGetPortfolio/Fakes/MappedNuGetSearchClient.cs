using D20Tek.NuGet.Portfolio.Abstractions;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal class MappedNuGetSearchClient(
    Dictionary<string, long> downloads,
    Dictionary<string, string[]>? ownerPackages = null) : INuGetSearchClient
{
    private readonly Dictionary<string, long> _downloads = downloads;
    private readonly Dictionary<string, string[]> _ownerPackages = ownerPackages ?? [];

    public List<string> PackageRequests { get; } = [];

    public List<string> OwnerRequests { get; } = [];

    public Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default)
    {
        PackageRequests.Add(packageId);
        return Task.FromResult(_downloads.TryGetValue(packageId, out var count)
            ? Result<NuGetPackageDownloads>.Success(new(packageId, [], count, []))
            : Result<NuGetPackageDownloads>.Failure(
                Error.NotFound("Package.NotFound", $"Package with id={packageId} not found.")));
    }

    public Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default)
    {
        OwnerRequests.Add(owner);
        var (name, ids) = _ownerPackages.FirstOrDefault(o => o.Key.Equals(owner, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(Result<NuGetPackageDownloads[]>.Success(
            [.. (ids ?? []).Select(id => new NuGetPackageDownloads(id, [name], _downloads[id], []))]));
    }
}
