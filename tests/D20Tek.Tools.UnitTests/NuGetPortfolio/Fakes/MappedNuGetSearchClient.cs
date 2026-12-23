using D20Tek.NuGet.Portfolio.Abstractions;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal class MappedNuGetSearchClient(Dictionary<string, long> downloads) : INuGetSearchClient
{
    private readonly Dictionary<string, long> _downloads = downloads;

    public Task<Result<long>> GetTotalDownloadsAsync(string packageId) =>
        Task.FromResult(_downloads.TryGetValue(packageId, out var count)
            ? Result<long>.Success(count)
            : Result<long>.Failure(Error.NotFound("Package.NotFound", $"Package with id={packageId} not found.")));
}
