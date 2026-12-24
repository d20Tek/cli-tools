using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Domain;

public sealed class TrackedPackageEntity : IEntity
{
    public const int PackageIdMaxLength = 256;
    public const int OwnerMaxLength = 64;

    public int Id { get; private set; }

    public string PackageId { get; private set; } = string.Empty;

    public string? Owner { get; private set; }

    public DateOnly DateAdded { get; private set; }

    public List<CollectionPackageEntity> Collections { get; private set; } = [];

    // Navigation collection property (must have setter or be initialized)
    [ExcludeFromCodeCoverage]
    public List<PackageSnapshotEntity> Snapshots { get; private set; } = [];

    private TrackedPackageEntity()
    {
    }

    private TrackedPackageEntity(int id, string packageId, DateOnly dateAdded)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(packageId, nameof(packageId));

        Id = id;
        PackageId = packageId;
        DateAdded = dateAdded;
    }

    public static Result<TrackedPackageEntity> Create(string packageId, string? owner = null) =>
        Validate(packageId)
            .Map(() => new TrackedPackageEntity(0, packageId, DateOnly.FromDateTime(DateTimeOffset.Now.LocalDateTime)))
            .Bind(p => p.SetOwner(owner));

    public Result<TrackedPackageEntity> Update(string packageId) =>
        Validate(packageId).Map(() =>
        {
            PackageId = packageId;
            return this;
        });

    public Result<TrackedPackageEntity> SetOwner(string? owner)
    {
        var value = string.IsNullOrWhiteSpace(owner) ? null : owner.Trim();
        if (value?.Length > OwnerMaxLength)
            return Result<TrackedPackageEntity>.Failure(Errors.OwnerMaxLength);

        Owner = value;
        return this;
    }

    public bool IsInCollection(int collectionId) => Collections.Any(c => c.CollectionId == collectionId);

    public Result<TrackedPackageEntity> AddToCollection(int collectionId)
    {
        if (IsInCollection(collectionId))
            return Result<TrackedPackageEntity>.Failure(Errors.PackageAlreadyInCollection(PackageId, collectionId));

        Collections.Add(new CollectionPackageEntity(collectionId, this));
        return this;
    }

    public Result<TrackedPackageEntity> RemoveFromCollection(int collectionId)
    {
        var link = Collections.FirstOrDefault(c => c.CollectionId == collectionId);
        if (link is null)
            return Result<TrackedPackageEntity>.Failure(Errors.PackageNotInCollection(PackageId, collectionId));

        Collections.Remove(link);
        return this;
    }

    private static ValidationErrors Validate(string packageId) =>
        ValidationErrors.Create()
                        .AddIfError(() => string.IsNullOrEmpty(packageId), Errors.PackageIdRequired)
                        .AddIfError(() => packageId.Length > PackageIdMaxLength, Errors.PackageIdMaxLength);
}
