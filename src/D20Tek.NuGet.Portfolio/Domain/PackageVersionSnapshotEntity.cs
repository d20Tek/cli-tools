using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Domain;

public sealed class PackageVersionSnapshotEntity : IEntity
{
    public const int VersionMaxLength = 128;

    public int Id { get; private set; }

    public int TrackedPackageId { get; private set; }

    [ExcludeFromCodeCoverage]
    public TrackedPackageEntity TrackedPackage { get; private set; } = null!;

    public string Version { get; private set; } = string.Empty;

    public DateOnly SnapshotDate { get; private set; }

    public long Downloads { get; private set; }

    [ExcludeFromCodeCoverage]
    private PackageVersionSnapshotEntity() { }

    private PackageVersionSnapshotEntity(
        TrackedPackageEntity trackedPackage,
        string version,
        DateOnly snapshotDate,
        long downloads)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version, nameof(version));
        ArgumentOutOfRangeException.ThrowIfNegative(downloads, nameof(downloads));

        TrackedPackage = trackedPackage;
        TrackedPackageId = trackedPackage.Id;
        Version = version;
        SnapshotDate = snapshotDate;
        Downloads = downloads;
    }

    public static PackageVersionSnapshotEntity Create(
        TrackedPackageEntity trackedPackage,
        string version,
        DateOnly snapshotDate,
        long downloads) =>
        new(trackedPackage, version, snapshotDate, downloads);

    public PackageVersionSnapshotEntity ChangeDownloads(long downloads)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(downloads, nameof(downloads));
        Downloads = downloads;
        return this;
    }
}
