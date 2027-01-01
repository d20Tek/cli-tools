using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using System.Globalization;

namespace D20Tek.NuGet.Portfolio.Features.Helpers;

internal static class DownloadsHelper
{
    private const string ErrorLabel = "[red]Error:[/]";
    private const string WarningLabel = "[yellow]Warning:[/]";
    private const string SuccessLabel = "[green]Success:[/]";

    public static async Task<Result<DownloadResults>> RetrieveDownloadSnapshots(
        this INuGetSearchClient client,
        TrackedPackageEntity[] packages)
    {
        var dataAsOf = (await client.GetDownloadsUpdatedAsync())?.LocalDateTime;
        var ownerResults = await client.GetOwnerPackages(packages);
        List<PackageSnapshotEntity> succeeded = [];
        List<Error> failed = [];
        Dictionary<TrackedPackageEntity, VersionDownloads[]> versions = [];
        foreach (var package in packages)
        {
            var downloads = ownerResults.TryGetValue(package.PackageId, out var found)
                ? found
                : await client.GetPackageAsync(package.PackageId);
            if (downloads.IsFailure)
            {
                failed.AddRange(downloads.GetErrors());
                continue;
            }

            succeeded.Add(PackageSnapshotEntity.Create(downloads.GetValue().Total, package));
            versions[package] = downloads.GetValue().Versions;
        }

        return new DownloadResults([.. succeeded], [.. failed]) { Versions = versions, DataAsOf = dataAsOf };
    }

    // one query per owner; packages missing from their owner's results fall back to a single lookup.
    private static async Task<Dictionary<string, NuGetPackageDownloads>> GetOwnerPackages(
        this INuGetSearchClient client,
        TrackedPackageEntity[] packages)
    {
        var results = new Dictionary<string, NuGetPackageDownloads>(StringComparer.OrdinalIgnoreCase);
        var owners = packages.Select(p => p.Owner).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var owner in owners)
        {
            var ownerPackages = await client.GetByOwnerAsync(owner);
            ownerPackages.Iter(found => found.ForEach(p => results.TryAdd(p.PackageId, p)));
        }

        return results;
    }

    public static async Task<int> RenderDownloadResultsAsync(
        this Task<Result<DownloadResults>> result,
        IAnsiConsole console,
        Func<DownloadResults, string> successMessage,
        bool quiet = false) =>
        (await result).Match(
            r => console.RenderDownloadResults(r, successMessage, quiet),
            e => console.RenderErrors(e));

    // quiet output is for unattended runs: only errors and the partial-failure warning are printed.
    private static int RenderDownloadResults(
        this IAnsiConsole console,
        DownloadResults results,
        Func<DownloadResults, string> successMessage,
        bool quiet)
    {
        if (results.AllFailed) return console.RenderErrors(results.Failed);

        if (!quiet)
        {
            console.RenderDownloadSnapshots(results.Succeeded);
            console.RenderFreshness(results);
        }

        console.RenderErrors(results.Failed);
        if (results.HasFailures)
            return console.RenderLine(WarningLabel, PartialMessage(results, successMessage), Globals.S_PARTIAL);

        return quiet ? Globals.S_OK : console.RenderLine(SuccessLabel, successMessage(results), Globals.S_OK);
    }

    private static void RenderDownloadSnapshots(this IAnsiConsole console, PackageSnapshotEntity[] snapshots) =>
        console.RenderTableWithTitle(
            "Collection package downloads",
            DownloadsTableBuilder.Create()
                                 .WithHeader()
                                 .WithRows(snapshots)
                                 .WithTotals(snapshots)
                                 .Build());

    private static void RenderFreshness(this IAnsiConsole console, DownloadResults results)
    {
        if (results.IsStale(DateTime.Now))
            console.MarkupLine($"{WarningLabel} {Markup.Escape(StaleMessage(results.DataAsOf))}");
        else if (results.DataAsOf is DateTime asOf)
            console.MarkupLine($"[grey]nuget.org download counts as of {FormatTime(asOf)}.[/]");
    }

    private static string StaleMessage(DateTime? dataAsOf) =>
        dataAsOf is DateTime asOf
            ? $"nuget.org hasn't updated its download counts since {FormatTime(asOf)}, so recent gains read low. " +
              "They catch up once it does."
            : "No package changed since the last snapshot. nuget.org may not have updated its download counts " +
              "yet; gains catch up once it does.";

    private static string FormatTime(DateTime time) => time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static int RenderErrors(this IAnsiConsole console, Error[] errors) =>
        console.ToIdentity()
               .Iter(c => errors.ForEach(e => c.MarkupLine($"{ErrorLabel} {Markup.Escape(e.Message)}")))
               .Pipe(_ => Globals.E_FAIL);

    private static int RenderLine(this IAnsiConsole console, string label, string message, int code) =>
        console.ToIdentity().Iter(c => c.MarkupLine($"{label} {Markup.Escape(message)}")).Pipe(_ => code);

    private static string PartialMessage(
        DownloadResults results,
        Func<DownloadResults, string> successMessage) =>
        $"{successMessage(results)} {results.Failed.Length} " +
        $"{(results.Failed.Length == 1 ? "package" : "packages")} failed.";
}
