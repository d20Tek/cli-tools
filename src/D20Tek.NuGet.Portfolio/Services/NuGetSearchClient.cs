using D20Tek.NuGet.Portfolio.Abstractions;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace D20Tek.NuGet.Portfolio.Services;

internal sealed class NuGetSearchClient(HttpClient httpClient) : INuGetSearchClient
{
    public const string ServiceIndexUrl = "https://api.nuget.org/v3/index.json";
    private const string SearchResourceType = "SearchQueryService";
    private const string DiagnosticsPath = "/search/diag";
    private const int PageSize = 1000;
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient = httpClient;
    private SearchEndpoint? _endpoint;

    // a region whose diagnostics hang must not hold up every run, so give up on it well before the search timeout.
    public TimeSpan DiagnosticsTimeout { get; init; } = TimeSpan.FromSeconds(10);

    public async Task<DateTimeOffset?> GetDownloadsUpdatedAsync(CancellationToken token = default)
    {
        try
        {
            return (await GetEndpointAsync(token)).DownloadsUpdated;
        }
        catch (Exception)
        {
            // the search queries report this failure; here it only means the time is unknown.
            return null;
        }
    }

    public Task<Result<NuGetPackageDownloads>> GetPackageAsync(string packageId, CancellationToken token = default) =>
        RunSearch($"package '{packageId}'", async () =>
        {
            var page = await QueryAsync($"packageid:{packageId}", 0, token);
            var match = page.Data.FirstOrDefault(p => p.Id.Equals(packageId, StringComparison.OrdinalIgnoreCase));
            return match is null
                ? Result<NuGetPackageDownloads>.Failure(PackageNotFound(packageId))
                : match.ToPackageDownloads();
        });

    public Task<Result<NuGetPackageDownloads[]>> GetByOwnerAsync(string owner, CancellationToken token = default) =>
        RunSearch($"owner '{owner}'", async () =>
        {
            List<NuGetPackageDownloads> packages = [];
            SearchPage page;
            do
            {
                page = await QueryAsync($"owner:{owner}", packages.Count, token);
                packages.AddRange(page.Data.Select(p => p.ToPackageDownloads()));
            }
            while (page.Data.Length > 0 && packages.Count < page.TotalHits);

            return Result<NuGetPackageDownloads[]>.Success([.. packages]);
        });

    private async Task<SearchPage> QueryAsync(string query, int skip, CancellationToken token)
    {
        var endpoint = await GetEndpointAsync(token);
        var url = $"{endpoint.QueryUrl}?q={Uri.EscapeDataString(query)}&skip={skip}&take={PageSize}" +
                  "&prerelease=true&semVerLevel=2.0.0";
        return await _httpClient.GetFromJsonAsync<SearchPage>(url, _jsonOptions, token)
            ?? throw new InvalidOperationException("The search service returned an empty response.");
    }

    // nuget.org runs search in more than one region, and one region's download counts can stall for days.
    // Each region's diagnostics say when it last loaded download counts, so use the freshest region, or the
    // first (primary) one when none of them say.
    private async Task<SearchEndpoint> GetEndpointAsync(CancellationToken token)
    {
        if (_endpoint is not null) return _endpoint;

        var index = await _httpClient.GetFromJsonAsync<ServiceIndex>(ServiceIndexUrl, _jsonOptions, token);
        var urls = index?.Resources.Where(r => r.Type == SearchResourceType).Select(r => r.Id).Distinct().ToArray();
        if (urls is null || urls.Length == 0)
            throw new InvalidOperationException($"The NuGet service index has no {SearchResourceType} resource.");

        // checked in parallel; WhenAll keeps the index order, so endpoints[0] is still the primary region.
        var endpoints = await Task.WhenAll(
            urls.Select(async url => new SearchEndpoint(url, await ReadDownloadsUpdatedAsync(url, token))));

        return _endpoint = endpoints.Where(e => e.DownloadsUpdated is not null).MaxBy(e => e.DownloadsUpdated)
                           ?? endpoints[0];
    }

    // the diagnostics endpoint isn't part of the documented API, so any failure just means "unknown".
    private async Task<DateTimeOffset?> ReadDownloadsUpdatedAsync(string queryUrl, CancellationToken token)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(DiagnosticsTimeout);
            var diagUrl = new Uri(new Uri(queryUrl), DiagnosticsPath);
            var diag = await _httpClient.GetFromJsonAsync<SearchDiagnostics>(diagUrl, _jsonOptions, timeout.Token);
            return diag?.AuxiliaryFiles?.Downloads?.LastModified;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static async Task<Result<T>> RunSearch<T>(string subject, Func<Task<Result<T>>> search)
        where T : notnull
    {
        try
        {
            return await search();
        }
        catch (Exception ex)
        {
            return Result<T>.Failure(
                Error.Unexpected("NuGet.Search.Failed", $"Could not get downloads for {subject}: {ex.Message}"));
        }
    }

    private static Error PackageNotFound(string packageId) =>
        Error.NotFound(
            "NuGet.Package.NotFound",
            $"The package '{packageId}' was not found on nuget.org (it may be unlisted).");

    private sealed record SearchEndpoint(string QueryUrl, DateTimeOffset? DownloadsUpdated);

    private sealed record SearchDiagnostics(AuxiliaryFiles? AuxiliaryFiles);

    private sealed record AuxiliaryFiles(AuxiliaryFile? Downloads);

    private sealed record AuxiliaryFile(DateTimeOffset? LastModified);

    private sealed record ServiceIndex(ServiceResource[] Resources);

    private sealed record ServiceResource(
        [property: JsonPropertyName("@id")] string Id,
        [property: JsonPropertyName("@type")] string Type);

    private sealed record SearchPage(int TotalHits, SearchResult[] Data);

    private sealed record SearchVersion(string Version, long Downloads);

    private sealed record SearchResult(string Id, JsonElement Owners, long TotalDownloads, SearchVersion[]? Versions)
    {
        public NuGetPackageDownloads ToPackageDownloads() =>
            new(Id,
                ReadOwners(Owners),
                TotalDownloads,
                [.. (Versions ?? []).Select(v => new VersionDownloads(v.Version, v.Downloads))]);

        // the search API documents owners as either a string or an array of strings.
        private static string[] ReadOwners(JsonElement owners) =>
            owners.ValueKind switch
            {
                JsonValueKind.String => [owners.GetString()!],
                JsonValueKind.Array => [.. owners.EnumerateArray().Select(o => o.GetString()!)],
                _ => []
            };
    }
}
