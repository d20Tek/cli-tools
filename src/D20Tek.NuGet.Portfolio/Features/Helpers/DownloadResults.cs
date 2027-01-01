using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.NuGet.Portfolio.Features.Helpers;

internal sealed record DownloadResults(PackageSnapshotEntity[] Succeeded, Error[] Failed)
{
    public static readonly TimeSpan MaxDataAge = TimeSpan.FromHours(24);

    public IReadOnlyDictionary<TrackedPackageEntity, VersionDownloads[]> Versions { get; init; } =
        new Dictionary<TrackedPackageEntity, VersionDownloads[]>();

    public int VersionsChanged { get; init; }

    // when nuget.org last refreshed these counts, in local time, if it said.
    public DateTime? DataAsOf { get; init; }

    // how many saved packages have the same total as their previous snapshot; null until the results are saved.
    public int? Unchanged { get; init; }

    public bool HasFailures => Failed.Length > 0;

    public bool AllFailed => HasFailures && Succeeded.Length == 0;

    // nuget.org's own timestamp decides when there is one; otherwise a run where no saved package moved is suspect.
    public bool IsStale(DateTime now) =>
        DataAsOf is DateTime asOf
            ? now - asOf > MaxDataAge
            : Unchanged is int unchanged && Succeeded.Length > 0 && unchanged == Succeeded.Length;
}
