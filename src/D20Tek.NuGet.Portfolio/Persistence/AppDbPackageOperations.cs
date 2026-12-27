using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal sealed record PackageMembership(TrackedPackageEntity Package, CollectionEntity? Collection, bool Created);

internal static class AppDbPackageOperations
{
    public static async Task<Result<PackageMembership>> TrackPackage(
        this AppDbContext context,
        string packageId,
        int? collectionId,
        string? owner = null) =>
        await GetOptionalCollection(context, collectionId)
            .BindAsync(collection => context.TrackPackage(packageId, collection, owner));

    public static async Task<Result<PackageMembership>> RemovePackageFromCollection(
        this AppDbContext context,
        string packageId,
        int collectionId) =>
        await context.Collections.GetEntityById(collectionId)
            .Bind(collection => context.GetTrackedPackageByPackageId(packageId)
                .Match(
                    p => p.RemoveFromCollection(collection.Id),
                    () => Result<TrackedPackageEntity>.Failure(Errors.PackageNotTracked(packageId)))
                .Map(p => new PackageMembership(p, collection, false)))
            .BindAsync(m => context.SaveMembership(m));

    public static Result<Optional<CollectionEntity>> GetOptionalCollection(
        this AppDbContext context,
        int? collectionId) =>
        collectionId is int id
            ? context.Collections.GetEntityById(id).Map(Optional<CollectionEntity>.Some)
            : Optional<CollectionEntity>.None();

    private static async Task<Result<PackageMembership>> TrackPackage(
        this AppDbContext context,
        string packageId,
        Optional<CollectionEntity> collection,
        string? owner)
    {
        var existing = context.GetTrackedPackageByPackageId(packageId);
        if (existing.IsSome && collection.IsNone)
            return Result<PackageMembership>.Failure(Errors.PackageAlreadyTracked(existing.Get().PackageId));

        return await existing
            .Match(Result<TrackedPackageEntity>.Success, () => TrackedPackageEntity.Create(packageId, owner))
            .Bind(p => collection.Match(c => p.AddToCollection(c.Id), () => Result<TrackedPackageEntity>.Success(p)))
            .Iter(p =>
            {
                if (existing.IsNone) context.TrackedPackages.Add(p);
            })
            .Map(p => new PackageMembership(p, collection.ToObj(), existing.IsNone))
            .BindAsync(m => context.SaveMembership(m));
    }

    private static async Task<Result<PackageMembership>> SaveMembership(
        this AppDbContext context,
        PackageMembership m) =>
        await TryAsync.RunAsync(async () =>
        {
            await context.SaveChangesAsync();
            return Result<PackageMembership>.Success(m);
        });
}
