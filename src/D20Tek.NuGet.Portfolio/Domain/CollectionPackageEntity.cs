using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Domain;

public sealed class CollectionPackageEntity
{
    public int CollectionId { get; private set; }

    public int TrackedPackageId { get; private set; }

    public CollectionEntity Collection { get; private set; } = null!;

    public TrackedPackageEntity TrackedPackage { get; private set; } = null!;

    [ExcludeFromCodeCoverage]
    private CollectionPackageEntity() { }

    internal CollectionPackageEntity(int collectionId, TrackedPackageEntity trackedPackage)
    {
        CollectionId = collectionId;
        TrackedPackage = trackedPackage;
        TrackedPackageId = trackedPackage.Id;
    }
}
