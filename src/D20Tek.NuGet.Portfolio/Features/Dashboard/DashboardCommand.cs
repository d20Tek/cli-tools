using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;
using D20Tek.NuGet.Portfolio.Features.Snapshots;
using D20Tek.NuGet.Portfolio.Persistence;
using Spectre.Console.Rendering;

namespace D20Tek.NuGet.Portfolio.Features.Dashboard;

internal sealed class DashboardCommand(IAnsiConsole console, AppDbContext dbContext) :
    Command<DashboardCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-c|--collection-id")]
        [Description("Limit the dashboard to one collection. Shows every tracked package when left out.")]
        public int? CollectionId { get; set; }

        [CommandOption("-t|--top")]
        [Description("The number of packages to list (default 20). Use 0 to list them all.")]
        [DefaultValue(DefaultTop)]
        public int Top { get; set; } = DefaultTop;

        [CommandOption("-s|--sort")]
        [Description("Sort packages by total, day, week (default), or change, largest first; or by name, A to Z.")]
        [DefaultValue(DashboardSort.Week)]
        public DashboardSort Sort { get; set; } = DashboardSort.Week;

        [CommandOption("-d|--date")]
        [Description("The day to report on. Defaults to today.")]
        public DateOnly? Date { get; set; }

        public override ValidationResult Validate() =>
            Top < 0 ? ValidationResult.Error("--top must be 0 or more.") : ValidationResult.Success();
    }

    private sealed record DashboardRow(string PackageId, PackageTrend Day, PackageTrend Week, long?[] Series);

    public const int DefaultTop = 20;
    private const int TopGainers = 5;
    private const int SeriesCells = 8;

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override int Execute(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render("Portfolio dashboard");
        var reportDate = settings.Date ?? DateOnlyExtensions.Today();
        var scope = settings.CollectionId is int id ? new SnapshotScope(id) : SnapshotScope.All;

        return scope.GetPackages(_dbContext, tracking: false)
                    .Bind(packages => _dbContext.GetPackageHistories(packages, reportDate))
                    .Map(histories => histories.Select(h => CreateRow(h, reportDate)).ToArray())
                    .Iter(rows => Render(rows, settings, $"Downloads ending {reportDate} ({scope.DisplayName})"))
                    .Render(_console, rows => $"Dashboard shows {rows.Length} tracked packages.");
    }

    private static DashboardRow CreateRow(PackageHistory history, DateOnly reportDate) =>
        new(history.PackageId,
            DownloadTrendCalculator.ForPackage(history.Points, reportDate, TrendPeriod.Day),
            DownloadTrendCalculator.ForPackage(history.Points, reportDate, TrendPeriod.Week),
            DownloadTrendCalculator.GainSeries(history.Points, reportDate, SeriesCells, TrendPeriod.Week));

    private void Render(DashboardRow[] rows, Settings settings, string title)
    {
        _console.WriteLine();
        if (rows.Length == 0)
        {
            _console.MarkupLine("No tracked packages yet. Track yours with: [yellow]package import --owner <name>[/]");
            return;
        }

        RenderSummary(rows);
        RenderTable(rows, settings, title);
        RenderTopGainers(rows);
    }

    private void RenderSummary(DashboardRow[] rows)
    {
        var day = DownloadTrendCalculator.ForPortfolio(rows.Select(r => r.Day));
        var week = DownloadTrendCalculator.ForPortfolio(rows.Select(r => r.Week));
        var dayGain = TrendFormatter.FormatPortfolioGain(day, rows.Any(r => r.Day.Gain is { IsExact: false }));
        var weekGain = TrendFormatter.FormatPortfolioGain(week, rows.Any(r => r.Week.Gain is { IsExact: false }));
        var leftOut = week.PackagesLeftOut > 0 ? $"  [grey]({week.PackagesLeftOut} left out)[/]" : "";

        _console.MarkupLine(
            $"[bold]{week.PackageCount} packages  {week.Total:N0} downloads[/]  " +
            $"{dayGain} today  {weekGain} this week{leftOut}");
    }

    private void RenderTable(DashboardRow[] rows, Settings settings, string title)
    {
        var unicode = _console.Profile.Capabilities.Unicode;
        var layout = DashboardLayout.For(_console.Profile.Width, rows.Max(r => r.PackageId.Length));
        var shown = SortRows(rows, settings.Sort).Take(settings.Top == 0 ? rows.Length : settings.Top).ToArray();

        var table = CreateTable(layout).Title(title);
        shown.ForEach(r => table.AddRow(CreateCells(r, layout, unicode)));

        _console.WriteLine();
        _console.Write(table);
        if (shown.Length < rows.Length)
            _console.MarkupLine($"[grey]and {rows.Length - shown.Length} more (use --top 0 to show all)[/]");
    }

    private static Table CreateTable(DashboardLayout layout)
    {
        var table = new Table().Border(TableBorder.Rounded)
                               .AddColumn(new TableColumn("Package"))
                               .AddColumn(new TableColumn("Total").RightAligned());
        if (layout.ShowDay) table.AddColumn(new TableColumn("+1d").RightAligned());
        table.AddColumn(new TableColumn("+7d").RightAligned());
        if (layout.ShowChange) table.AddColumn(new TableColumn("vs prev").RightAligned());
        if (layout.ShowTrend) table.AddColumn(new TableColumn("8 weeks"));
        return table;
    }

    private static IRenderable[] CreateCells(DashboardRow row, DashboardLayout layout, bool unicode)
    {
        List<IRenderable> cells =
        [
            new Text(row.PackageId).Overflow(Overflow.Ellipsis),
            new Text(TrendFormatter.FormatTotal(row.Week.Latest))
        ];
        if (layout.ShowDay) cells.Add(new Text(TrendFormatter.FormatGain(row.Day.Gain)));
        cells.Add(new Text(TrendFormatter.FormatGain(row.Week.Gain)));
        if (layout.ShowChange) cells.Add(new Markup(TrendFormatter.FormatChange(row.Week.Change, unicode)));
        if (layout.ShowTrend) cells.Add(new Sparkline(row.Series));
        return [.. cells];
    }

    private static IEnumerable<DashboardRow> SortRows(DashboardRow[] rows, DashboardSort sort) =>
        sort == DashboardSort.Name
            ? rows.OrderBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase)
            : SortByKey(rows, sort);

    private static IEnumerable<DashboardRow> SortByKey(DashboardRow[] rows, DashboardSort sort) =>
        rows.Select(r => (Row: r, Key: SortKey(r, sort)))
            .OrderByDescending(x => x.Key is not null)
            .ThenByDescending(x => x.Key)
            .ThenByDescending(x => x.Row.Week.Latest?.Downloads)
            .ThenBy(x => x.Row.PackageId, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.Row);

    private static double? SortKey(DashboardRow row, DashboardSort sort) =>
        sort switch
        {
            DashboardSort.Total => row.Week.Latest?.Downloads,
            DashboardSort.Day => row.Day.Gain?.Value,
            DashboardSort.Change => row.Week.Change,
            _ => row.Week.Gain?.Value
        };

    private void RenderTopGainers(DashboardRow[] rows)
    {
        var gainers = rows.Where(r => r.Week.Gain is { Value: > 0 })
                          .OrderByDescending(r => r.Week.Gain!.Value)
                          .ThenBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase)
                          .Take(TopGainers)
                          .Select(r => (r.PackageId, r.Week.Gain!.Value))
                          .ToArray();
        if (gainers.Length == 0) return;

        _console.WriteLine();
        _console.MarkupLine("[bold]Top gainers this week[/]");
        _console.Write(GainBars.Create(gainers, _console.Profile.Width, _console.Profile.Capabilities.Unicode));
    }
}
