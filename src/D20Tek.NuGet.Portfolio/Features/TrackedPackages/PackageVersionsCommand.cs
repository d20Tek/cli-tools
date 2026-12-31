using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal sealed class PackageVersionsCommand(IAnsiConsole console, AppDbContext dbContext) :
    Command<PackageVersionsCommand.Settings>
{
    public sealed class Settings : PackageSettings
    {
        [CommandOption("-t|--top")]
        [Description("The number of versions to list (default 20). Use 0 to list them all.")]
        [DefaultValue(DefaultTop)]
        public int Top { get; set; } = DefaultTop;

        [CommandOption("-s|--sort")]
        [Description("Sort by day, week (default), month, or total, largest first; or by version, newest first.")]
        [DefaultValue(VersionSort.Week)]
        public VersionSort Sort { get; set; } = VersionSort.Week;

        public override ValidationResult Validate() =>
            Top < 0 ? ValidationResult.Error("--top must be 0 or more.") : base.Validate();
    }

    private sealed record PackageVersions(
        TrackedPackageEntity Package,
        DownloadPoint? Latest,
        DateOnly End,
        VersionSummary[] Rows);

    public const int DefaultTop = 20;

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override int Execute(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render("Package versions");
        var reportDate = settings.Date ?? DateOnlyExtensions.Today();

        return settings.FindPackage(_dbContext, _console)
            .Bind(p => _dbContext.GetPackageHistories([p], reportDate)
                .Bind(h => _dbContext.GetVersionHistory(p.Id, reportDate)
                    .Map(v => CreateVersions(p, h[0].Points, v, reportDate))))
            .Iter(v => Render(v, settings))
            .Render(_console, v => $"Showed {CountVersions(v.Rows)} of '{v.Package.PackageId}'.");
    }

    private static string CountVersions(VersionSummary[] rows) =>
        rows.Length == 1 ? "1 version" : $"{rows.Length} versions";

    // gains end on the package's latest snapshot, so a day without a snapshot yet doesn't read as zero downloads.
    private static PackageVersions CreateVersions(
        TrackedPackageEntity package,
        DownloadPoint[] points,
        VersionPoint[] versions,
        DateOnly reportDate)
    {
        var latest = points.Where(p => p.Date <= reportDate).MaxBy(p => p.Date);
        var end = latest?.Date ?? reportDate;
        return new(package, latest, end, VersionTrendCalculator.Summarize(versions, end));
    }

    private void Render(PackageVersions versions, Settings settings)
    {
        var package = versions.Package;
        _console.WriteLine();
        _console.MarkupLine(
            $"[bold]{Markup.Escape(package.PackageId)}[/]  {CountVersions(versions.Rows)}  " +
            $"{TrendFormatter.FormatTotal(versions.Latest)} total");

        if (versions.Rows.Length == 0)
        {
            _console.MarkupLine("[grey]No version history yet. snapshot add collects it.[/]");
            return;
        }

        if (versions.Rows[0].Month is { IsExact: false } partial)
            _console.MarkupLine(
                $"[grey]Version history starts {partial.From}; gains marked ~ are counted from then.[/]");

        RenderTable(versions.Rows, settings, $"Downloads by version ending {versions.End}");
    }

    private void RenderTable(VersionSummary[] rows, Settings settings, string title)
    {
        var shown = SortRows(rows, settings.Sort).Take(settings.Top == 0 ? rows.Length : settings.Top).ToArray();
        var table = new Table().Border(TableBorder.Rounded)
                               .Title(title)
                               .ShowFooters()
                               .AddColumn(new TableColumn("Version").Footer("[grey]All versions[/]"))
                               .AddColumn(TotalColumn("Total", $"{rows.Sum(r => r.Total):N0}"))
                               .AddColumn(TotalColumn("+1d", SumGains(rows.Select(r => r.Day))))
                               .AddColumn(TotalColumn("+7d", SumGains(rows.Select(r => r.Week))))
                               .AddColumn(TotalColumn("+1mo", SumGains(rows.Select(r => r.Month))));
        shown.ForEach(r => table.AddRow(
            new Text(r.Version).Overflow(Overflow.Ellipsis),
            new Text(r.Total.ToString("N0")),
            new Text(TrendFormatter.FormatGain(r.Day)),
            new Text(TrendFormatter.FormatGain(r.Week)),
            new Text(TrendFormatter.FormatGain(r.Month))));

        _console.WriteLine();
        _console.Write(table);
        if (shown.Length < rows.Length)
            _console.MarkupLine($"[grey]and {rows.Length - shown.Length} more (use --top 0 to show all)[/]");
    }

    private static TableColumn TotalColumn(string header, string footer) =>
        new TableColumn(header).RightAligned().Footer($"[grey]{footer}[/]");

    // every version shares the package's history start, so the gains for one period are all null or all set.
    private static string SumGains(IEnumerable<Gain?> gains)
    {
        var all = gains.ToArray();
        return TrendFormatter.FormatGain(all[0] is { } first ? first with { Value = all.Sum(g => g!.Value) } : null);
    }

    private static IEnumerable<VersionSummary> SortRows(VersionSummary[] rows, VersionSort sort) =>
        sort == VersionSort.Version
            ? rows
            : rows.Select(r => (Row: r, Key: SortKey(r, sort)))
                  .OrderByDescending(x => x.Key is not null)
                  .ThenByDescending(x => x.Key)
                  .Select(x => x.Row);

    private static long? SortKey(VersionSummary row, VersionSort sort) =>
        sort switch
        {
            VersionSort.Day => row.Day?.Value,
            VersionSort.Month => row.Month?.Value,
            VersionSort.Total => row.Total,
            _ => row.Week?.Value
        };
}
