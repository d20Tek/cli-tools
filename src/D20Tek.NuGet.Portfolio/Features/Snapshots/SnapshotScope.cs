using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Snapshots;

internal sealed record SnapshotScope(int? CollectionId)
{
    public static readonly SnapshotScope All = new((int?)null);

    public string Name => CollectionId is int id ? $"collection {id}" : "all";

    public string DisplayName => CollectionId is null ? "all packages" : Name;

    public static Result<SnapshotScope> Resolve(
        IAnsiConsole console,
        bool all,
        int? collectionId,
        bool quiet = false) =>
        (all, collectionId, quiet) switch
        {
            (true, not null, _) => Result<SnapshotScope>.Failure(Errors.SnapshotScopeConflict),
            (true, null, _) => All,
            (false, int id, _) => new SnapshotScope(id),
            (false, null, true) => Result<SnapshotScope>.Failure(Errors.SnapshotScopeRequired),
            _ => new SnapshotScope(console.AskIfDefault(0, "Enter the collection id:", Globals.AppPrompt))
        };

    public Result<TrackedPackageEntity[]> GetPackages(AppDbContext dbContext, bool tracking) =>
        CollectionId is int id
            ? dbContext.Collections.GetEntityById(id).Map(_ => GetCollectionPackages(dbContext, id, tracking))
            : tracking ? dbContext.GetAllTrackedPackagesAsTracking() : dbContext.GetAllTrackedPackages();

    private static TrackedPackageEntity[] GetCollectionPackages(AppDbContext dbContext, int id, bool tracking) =>
        tracking
            ? dbContext.GetTrackPackagesByCollectionIdAsTracking(id)
            : dbContext.GetTrackPackagesByCollectionId(id);
}
