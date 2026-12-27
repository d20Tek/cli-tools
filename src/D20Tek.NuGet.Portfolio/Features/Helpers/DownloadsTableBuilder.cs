using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.NuGet.Portfolio.Features.Helpers;

internal sealed class DownloadsTableBuilder
{
    private readonly Table _table;

    private DownloadsTableBuilder() =>
        _table = new Table().Border(TableBorder.Rounded);

    public static DownloadsTableBuilder Create() => new();

    public DownloadsTableBuilder WithHeader() =>
        _table.AddColumns(
                new TableColumn("Id").Centered(),
                new TableColumn("Package Id"),
                new TableColumn("Downloads").RightAligned())
              .Pipe(_ => this);

    public DownloadsTableBuilder WithRows(PackageSnapshotEntity[] snapshots) =>
        (snapshots.Length == 0).ToIdentity()
                   .Iter(x => x.IfTrueOrElse(
                            () => _table.AddRow("", "No package downloads exist..."),
                            () => snapshots.ForEach(
                                    p => _table.AddRow(
                                            p.TrackedPackageId.ToString(),
                                            p.TrackedPackage.PackageId,
                                            p.Downloads.ToString("N0")))))
                   .Pipe(_ => this);

    // totals go in the footer so the table draws the dividing line at whatever width it ends up.
    public DownloadsTableBuilder WithTotals(PackageSnapshotEntity[] snapshots)
    {
        string[] footers = ["-", "Total", $"{SumLatestDownloads(snapshots):N0}"];
        _table.ShowFooters();
        _table.Columns.Zip(footers).ForEach(c => c.First.Footer = new Markup($"[grey]{c.Second}[/]"));
        return this;
    }

    private static long SumLatestDownloads(PackageSnapshotEntity[] snapshots) =>
        snapshots.GroupBy(s => s.TrackedPackage.PackageId, StringComparer.OrdinalIgnoreCase)
                 .Sum(g => g.MaxBy(s => s.SnapshotDate)!.Downloads);

    public Table Build() => _table;
}
