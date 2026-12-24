using D20Tek.NuGet.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal static class AppDbQueries
{
    public static Result<T> GetEntityById<T>(this DbSet<T> set, int id) where T : class, IEntity =>
        set.FirstOrDefault(x => x.Id == id)?
            .Pipe(Result<T>.Success) ?? Result<T>.Failure(Errors.EntityNotFound(typeof(T).Name, id));

    public static CollectionEntity[] GetAllCollections(this AppDbContext context) =>
        [.. context.Collections.AsNoTracking()];

    public static TrackedPackageEntity[] GetAllTrackedPackages(this AppDbContext context) =>
        [.. context.TrackedPackages.AsNoTracking().Include(x => x.Collections).ThenInclude(x => x.Collection)];

    public static TrackedPackageEntity[] GetAllTrackedPackagesAsTracking(this AppDbContext context) =>
        [.. context.TrackedPackages];

    public static TrackedPackageEntity[] GetTrackPackagesByCollectionId(this AppDbContext context, int collectionId) =>
        [.. context.TrackedPackages.AsNoTracking().Where(x => x.Collections.Any(c => c.CollectionId == collectionId))];

    public static TrackedPackageEntity[] GetTrackPackagesByCollectionIdAsTracking(this AppDbContext context, int collectionId) =>
        [.. context.TrackedPackages.Where(x => x.Collections.Any(c => c.CollectionId == collectionId))];

    public static Optional<TrackedPackageEntity> GetTrackedPackageByPackageId(
        this AppDbContext context,
        string packageId) =>
        context.TrackedPackages.Include(x => x.Collections)
                               .FirstOrDefault(x => x.PackageId == packageId)
                               .ToOptional();

    public static bool IsPackageIdTrackedByOther(this AppDbContext context, string packageId, int id) =>
        context.TrackedPackages.Any(x => x.PackageId == packageId && x.Id != id);

    public static Result<TrackedPackageEntity> GetTrackedPackageDetails(this AppDbContext context, int id) =>
        ToResult(
            PackageDetails(context).FirstOrDefault(x => x.Id == id),
            Errors.EntityNotFound(nameof(TrackedPackageEntity), id));

    public static Result<TrackedPackageEntity> GetTrackedPackageDetails(this AppDbContext context, string packageId) =>
        ToResult(
            PackageDetails(context).FirstOrDefault(x => x.PackageId == packageId),
            Errors.PackageNotTracked(packageId));

    private static IQueryable<TrackedPackageEntity> PackageDetails(AppDbContext context) =>
        context.TrackedPackages.AsNoTracking().Include(x => x.Collections).ThenInclude(x => x.Collection);

    private static Result<TrackedPackageEntity> ToResult(TrackedPackageEntity? package, Error notFound) =>
        package is null ? Result<TrackedPackageEntity>.Failure(notFound) : package;
}
