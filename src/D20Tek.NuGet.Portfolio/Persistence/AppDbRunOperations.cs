using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal static class AppDbRunOperations
{
    public static async Task<Result<SnapshotRunEntity>> RecordSnapshotRun(
        this AppDbContext context,
        SnapshotRunEntity run) =>
        await TryAsync.RunAsync(async () =>
        {
            // changes left over from a failed save must not be retried along with the run record.
            context.ChangeTracker.Clear();
            context.SnapshotRuns.Add(run);
            await context.SaveChangesAsync();
            return Result<SnapshotRunEntity>.Success(run);
        });
}
