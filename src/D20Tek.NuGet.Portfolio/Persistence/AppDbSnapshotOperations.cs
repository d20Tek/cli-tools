using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Export;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using Microsoft.EntityFrameworkCore;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal static class AppDbSnapshotOperations
{
    public static async Task<Result<DownloadResults>> SaveDownloadResults(
        this AppDbContext context,
        DownloadResults results) =>
        await TryAsync.RunAsync(async () =>
        {
            var unchanged = results.Succeeded.Count(snapshot => context.IsUnchanged(snapshot));
            var versionsChanged = results.Succeeded.Sum(snapshot =>
            {
                context.GetSnapshot(snapshot.TrackedPackageId, snapshot.SnapshotDate)
                       .Match(
                            s => s.ChangeDownloads(snapshot.Downloads),
                            () => context.PackageSnapshots.Add(snapshot).Entity);
                return context.StageVersionSnapshots(snapshot, results.Versions[snapshot.TrackedPackage]);
            });

            await context.SaveChangesAsync();
            return Result<DownloadResults>.Success(
                results with { VersionsChanged = versionsChanged, Unchanged = unchanged });
        });

    // compares with the package's newest snapshot from an earlier day; a first snapshot is never unchanged.
    private static bool IsUnchanged(this AppDbContext context, PackageSnapshotEntity snapshot) =>
        context.PackageSnapshots.AsNoTracking()
                                .Where(s => s.TrackedPackageId == snapshot.TrackedPackageId &&
                                            s.SnapshotDate < snapshot.SnapshotDate)
                                .OrderByDescending(s => s.SnapshotDate)
                                .Select(s => (long?)s.Downloads)
                                .FirstOrDefault() == snapshot.Downloads;

    // a version row is written only when its count differs from that version's latest row before today.
    private static int StageVersionSnapshots(
        this AppDbContext context,
        PackageSnapshotEntity snapshot,
        VersionDownloads[] versions)
    {
        var date = snapshot.SnapshotDate;
        var rows = context.PackageVersionSnapshots
                          .Where(v => v.TrackedPackageId == snapshot.TrackedPackageId && v.SnapshotDate <= date)
                          .ToArray();
        var today = rows.Where(r => r.SnapshotDate == date)
                        .ToDictionary(r => r.Version, StringComparer.OrdinalIgnoreCase);
        var previous = rows.Where(r => r.SnapshotDate < date)
                           .GroupBy(r => r.Version, StringComparer.OrdinalIgnoreCase)
                           .ToDictionary(
                               g => g.Key,
                               g => g.MaxBy(r => r.SnapshotDate)!.Downloads,
                               StringComparer.OrdinalIgnoreCase);

        var changed = 0;
        foreach (var version in versions)
        {
            if (today.TryGetValue(version.Version, out var row))
            {
                if (row.Downloads == version.Downloads) continue;
                row.ChangeDownloads(version.Downloads);
            }
            else
            {
                if (previous.TryGetValue(version.Version, out var last) && last == version.Downloads) continue;
                var created = PackageVersionSnapshotEntity.Create(
                    snapshot.TrackedPackage,
                    version.Version,
                    date,
                    version.Downloads);
                today[version.Version] = context.PackageVersionSnapshots.Add(created).Entity;
            }

            changed++;
        }

        return changed;
    }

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
        await TryAsync.RunAsync(async () =>
        {
            var packageIds = context.GetTrackPackagesByCollectionId(collectionId).Select(p => p.Id).ToArray();
            var snapshots = context.PackageSnapshots
                                   .Where(s => packageIds.Contains(s.TrackedPackageId) &&
                                               s.SnapshotDate == snapshotDate)
                                   .ToArray();
            context.PackageSnapshots.RemoveRange(snapshots);
            context.PackageVersionSnapshots.RemoveRange(
                context.PackageVersionSnapshots.Where(v => packageIds.Contains(v.TrackedPackageId) &&
                                                           v.SnapshotDate == snapshotDate));

            await context.SaveChangesAsync();
            return Result<int>.Success(snapshots.Length);
        });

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

    public static Result<PackageHistory[]> GetPackageHistories(
        this AppDbContext context,
        TrackedPackageEntity[] packages,
        DateOnly onOrBefore) =>
        Try.Run<PackageHistory[]>(() =>
        {
            var ids = packages.Select(p => p.Id).ToArray();
            var history = context.PackageSnapshots.AsNoTracking()
                                 .Where(s => ids.Contains(s.TrackedPackageId) && s.SnapshotDate <= onOrBefore)
                                 .ToArray()
                                 .ToLookup(s => s.TrackedPackageId);
            return packages.Select(p => new PackageHistory(p.PackageId, history[p.Id].ToDownloadPoints())).ToArray();
        });

    public static Result<VersionPoint[]> GetVersionHistory(
        this AppDbContext context,
        int trackedPackageId,
        DateOnly onOrBefore) =>
        Try.Run<VersionPoint[]>(() =>
            context.PackageVersionSnapshots.AsNoTracking()
                   .Where(v => v.TrackedPackageId == trackedPackageId && v.SnapshotDate <= onOrBefore)
                   .Select(v => new VersionPoint(v.Version, v.SnapshotDate, v.Downloads))
                   .ToArray());

    public static Result<PackageDownloadRow[]> GetPackageDownloadRows(
        this AppDbContext context,
        TrackedPackageEntity[] packages,
        DateOnly from,
        DateOnly to) =>
        Try.Run<PackageDownloadRow[]>(() =>
        {
            var names = packages.ToDictionary(p => p.Id, p => p.PackageId);
            var ids = names.Keys.ToArray();
            return context.PackageSnapshots.AsNoTracking()
                          .Where(s => ids.Contains(s.TrackedPackageId))
                          .Where(s => s.SnapshotDate >= from && s.SnapshotDate <= to)
                          .ToArray()
                          .Select(s => new PackageDownloadRow(names[s.TrackedPackageId], s.SnapshotDate, s.Downloads))
                          .OrderBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase)
                          .ThenBy(r => r.Date)
                          .ToArray();
        });

    public static Result<VersionDownloadRow[]> GetVersionDownloadRows(
        this AppDbContext context,
        TrackedPackageEntity[] packages,
        DateOnly from,
        DateOnly to) =>
        Try.Run<VersionDownloadRow[]>(() =>
        {
            var names = packages.ToDictionary(p => p.Id, p => p.PackageId);
            var ids = names.Keys.ToArray();
            return context.PackageVersionSnapshots.AsNoTracking()
                          .Where(v => ids.Contains(v.TrackedPackageId))
                          .Where(v => v.SnapshotDate >= from && v.SnapshotDate <= to)
                          .ToArray()
                          .Select(v => new VersionDownloadRow(
                              names[v.TrackedPackageId], v.Version, v.SnapshotDate, v.Downloads))
                          .OrderBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase)
                          .ThenBy(r => r.Date)
                          .ThenBy(r => r.Version, StringComparer.OrdinalIgnoreCase)
                          .ToArray();
        });
}
