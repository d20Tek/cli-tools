using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.NuGet.Portfolio.Features.Helpers;

internal sealed record DownloadResults(PackageSnapshotEntity[] Succeeded, Error[] Failed)
{
    public IReadOnlyDictionary<TrackedPackageEntity, VersionDownloads[]> Versions { get; init; } =
        new Dictionary<TrackedPackageEntity, VersionDownloads[]>();

    public int VersionsChanged { get; init; }

    public bool HasFailures => Failed.Length > 0;

    public bool AllFailed => HasFailures && Succeeded.Length == 0;
}
