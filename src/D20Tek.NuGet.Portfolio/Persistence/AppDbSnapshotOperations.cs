using D20Tek.NuGet.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal static class AppDbSnapshotOperations
{
    public static async Task<Result<PackageSnapshotEntity[]>> UpsertSnapshots(
        this AppDbContext context,
        PackageSnapshotEntity[] snapshots) =>
        await TryAsync.RunAsync(async () =>
        {
            snapshots.ForEach(snapshot =>
                context.GetSnapshot(snapshot.TrackedPackageId, snapshot.SnapshotDate)
                       .Match(
                            s => s.ChangeDownloads(snapshot.Downloads),
                            () => context.PackageSnapshots.Add(snapshot).Entity));

            await context.SaveChangesAsync();
            return Result<PackageSnapshotEntity[]>.Success(snapshots);
        });

    private static Optional<PackageSnapshotEntity> GetSnapshot(
        this AppDbContext context,
        int trackedPackageId,
        DateOnly snapshotDate) =>
        context.PackageSnapshots.FirstOrDefault(x => x.TrackedPackageId == trackedPackageId &&
                                                     x.SnapshotDate == snapshotDate).ToOptional();

    public static async Task<Result<int>> DeleteSnapshotsByDate(
        this AppDbContext context,
        int collectionId,
        DateOnly snapshotDate) =>
        await TryAsync.RunAsync(() =>
            context.GetTrackPackagesByCollectionId(collectionId)
                   .SelectMany(x => context.PackageSnapshots
                                           .Where(y => y.TrackedPackageId == x.Id && y.SnapshotDate == snapshotDate))
                                           .ToIdentity()
                   .Iter(snapshots => snapshots.ForEach(s => context.PackageSnapshots.Remove(s)))
                   .Pipe(async _ =>
                   {
                       var changes = await context.SaveChangesAsync();
                       return Result<int>.Success(changes);
                   }));

    public static Result<PackageSnapshotEntity[]> GetSnapshotsForCollection(
        this AppDbContext context,
        int collectionId,
        DateOnly snapshotDate) =>
        Try.Run<PackageSnapshotEntity[]>(() =>
            context.GetTrackPackagesByCollectionId(collectionId)
                   .SelectMany(x => context.PackageSnapshots
                                           .Where(y => y.TrackedPackageId == x.Id && y.SnapshotDate == snapshotDate)
                                           .Include(i => i.TrackedPackage))
                   .ToArray());

    [ExcludeFromCodeCoverage]
    public static Result<PackageSnapshotEntity[]> GetSnapshotsForCollection(
        this AppDbContext context,
        int collectionId,
        DateRange dateRange) =>
        Try.Run<PackageSnapshotEntity[]>([ExcludeFromCodeCoverage] () =>
            context.GetTrackPackagesByCollectionId(collectionId)
                   .SelectMany(x => context.PackageSnapshots
                                           .Where(y => y.TrackedPackageId == x.Id && 
                                                      (y.SnapshotDate >= dateRange.Start && y.SnapshotDate <= dateRange.End))
                                           .Include(i => i.TrackedPackage))
                   .ToArray());
}
