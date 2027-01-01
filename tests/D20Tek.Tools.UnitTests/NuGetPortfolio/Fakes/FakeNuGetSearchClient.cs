using D20Tek.NuGet.Portfolio.Abstractions;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal class FakeNuGetSearchClient(int downloadCount) : INuGetSearchClient
{
    private readonly int _downloadCount = downloadCount;

    public Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default) =>
        Task.FromResult<Result<NuGetPackageDownloads>>(new NuGetPackageDownloads(packageId, [], _downloadCount, []));

    [ExcludeFromCodeCoverage]
    public Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default) =>
        Task.FromResult<Result<NuGetPackageDownloads[]>>(Array.Empty<NuGetPackageDownloads>());

    public Task<DateTimeOffset?> GetDownloadsUpdatedAsync(CancellationToken token = default) =>
        Task.FromResult<DateTimeOffset?>(null);
}

internal class ErrorNuGetSearchClient : INuGetSearchClient
{
    public Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default) =>
        Task.FromResult(Result<NuGetPackageDownloads>.Failure(
            Error.NotFound("Package.NotFound", $"Package with id={packageId} not found.")));

    public Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default) =>
        Task.FromResult(Result<NuGetPackageDownloads[]>.Failure(
            Error.Unexpected("Owner.Failed", $"Could not get packages for owner {owner}.")));

    public Task<DateTimeOffset?> GetDownloadsUpdatedAsync(CancellationToken token = default) =>
        Task.FromResult<DateTimeOffset?>(null);
}
