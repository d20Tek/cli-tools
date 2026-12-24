namespace D20Tek.NuGet.Portfolio.Domain.Trends;

public static class DownloadPointExtensions
{
    public static DownloadPoint[] ToDownloadPoints(this IEnumerable<PackageSnapshotEntity> snapshots) =>
        [.. snapshots.Select(s => new DownloadPoint(s.SnapshotDate, s.Downloads))];
}
