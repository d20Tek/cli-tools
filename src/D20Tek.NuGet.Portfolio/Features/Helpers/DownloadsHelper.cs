using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;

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
        var ownerResults = await client.GetOwnerPackages(packages);
        List<PackageSnapshotEntity> succeeded = [];
        List<Error> failed = [];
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
        }

        return new DownloadResults([.. succeeded], [.. failed]);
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
        Func<PackageSnapshotEntity[], string> successMessage) =>
        (await result).Match(
            r => console.RenderDownloadResults(r, successMessage),
            e => console.RenderErrors(e));

    private static int RenderDownloadResults(
        this IAnsiConsole console,
        DownloadResults results,
        Func<PackageSnapshotEntity[], string> successMessage)
    {
        if (results.AllFailed) return console.RenderErrors(results.Failed);

        console.RenderDownloadSnapshots(results.Succeeded);
        console.RenderErrors(results.Failed);
        return results.HasFailures
            ? console.RenderLine(WarningLabel, PartialMessage(results, successMessage), Globals.S_PARTIAL)
            : console.RenderLine(SuccessLabel, successMessage(results.Succeeded), Globals.S_OK);
    }

    private static void RenderDownloadSnapshots(this IAnsiConsole console, PackageSnapshotEntity[] snapshots) =>
        console.RenderTableWithTitle(
            "Collection package downloads",
            DownloadsTableBuilder.Create()
                                 .WithHeader()
                                 .WithRows(snapshots)
                                 .WithTotals(snapshots)
                                 .Build());

    private static int RenderErrors(this IAnsiConsole console, Error[] errors) =>
        console.ToIdentity()
               .Iter(c => errors.ForEach(e => c.MarkupLine($"{ErrorLabel} {Markup.Escape(e.Message)}")))
               .Pipe(_ => Globals.E_FAIL);

    private static int RenderLine(this IAnsiConsole console, string label, string message, int code) =>
        console.ToIdentity().Iter(c => c.MarkupLine($"{label} {Markup.Escape(message)}")).Pipe(_ => code);

    private static string PartialMessage(
        DownloadResults results,
        Func<PackageSnapshotEntity[], string> successMessage) =>
        $"{successMessage(results.Succeeded)} {results.Failed.Length} " +
        $"{(results.Failed.Length == 1 ? "package" : "packages")} failed.";
}
