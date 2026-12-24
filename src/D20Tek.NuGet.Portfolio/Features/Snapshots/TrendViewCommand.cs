using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Snapshots;

internal abstract class TrendViewCommand(IAnsiConsole console, AppDbContext dbContext, TrendView view) :
    Command<TrendViewCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-c|--collection-id")]
        [Description("The numeric id of the collection to show.")]
        public int? CollectionId { get; set; }

        [CommandOption("-a|--all")]
        [Description("Show every tracked package, whether or not it is in a collection.")]
        public bool All { get; set; }

        [CommandOption("-d|--date")]
        [Description("The last day of the period to show. Defaults to today.")]
        public DateOnly? Date { get; set; }
    }

    private sealed record TrendRow(string PackageId, PackageTrend Trend, long?[] Series);

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;
    private readonly TrendView _view = view;

    public override int Execute(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render($"Package downloads by {_view.Name}");
        var reportDate = settings.Date ?? DateOnlyExtensions.Today();

        return SnapshotScope.Resolve(_console, settings.All, settings.CollectionId)
            .Bind(scope => scope.GetPackages(_dbContext, tracking: false)
                                .Bind(packages => CreateRows(packages, reportDate))
                                .Iter(rows => RenderRows(rows, Title(scope, reportDate))))
            .Render(_console, rows => $"Retrieved {_view.Name} trends for {rows.Length} tracked packages.");
    }

    private Result<TrendRow[]> CreateRows(TrackedPackageEntity[] packages, DateOnly reportDate) =>
        _dbContext.GetDownloadHistory([.. packages.Select(p => p.Id)], reportDate)
                  .Map(history => SortRows(packages.Select(p => CreateRow(p, history, reportDate))));

    private TrendRow CreateRow(
        TrackedPackageEntity package,
        IReadOnlyDictionary<int, DownloadPoint[]> history,
        DateOnly reportDate)
    {
        var points = history.GetValueOrDefault(package.Id, []);
        return new(
            package.PackageId,
            DownloadTrendCalculator.ForPackage(points, reportDate, _view.Period),
            DownloadTrendCalculator.GainSeries(points, reportDate, _view.Cells, _view.CellPeriod));
    }

    private static TrendRow[] SortRows(IEnumerable<TrendRow> rows) =>
        [.. rows.OrderByDescending(r => r.Trend.Gain is not null)
                .ThenByDescending(r => r.Trend.Gain?.Value)
                .ThenByDescending(r => r.Trend.Latest?.Downloads)
                .ThenBy(r => r.PackageId, StringComparer.OrdinalIgnoreCase)];

    private string Title(SnapshotScope scope, DateOnly reportDate) =>
        $"Downloads by {_view.Name} ending {reportDate} ({(scope.CollectionId is null ? "all packages" : scope.Name)})";

    private void RenderRows(TrendRow[] rows, string title)
    {
        var unicode = _console.Profile.Capabilities.Unicode;
        var portfolio = DownloadTrendCalculator.ForPortfolio(rows.Select(r => r.Trend));
        var table = CreateTable(portfolio);

        if (rows.Length == 0) table.AddRow("No tracked packages to show...");
        rows.ForEach(r => table.AddRow(
            new Text(r.PackageId),
            new Text(TrendFormatter.FormatTotal(r.Trend.Latest)),
            new Text(TrendFormatter.FormatGain(r.Trend.Gain)),
            new Markup(TrendFormatter.FormatChange(r.Trend.Change, unicode)),
            new Sparkline(r.Series)));

        _console.WriteLine();
        _console.Write(table.Title(title));
        _console.MarkupLine(Legend(portfolio));
    }

    private Table CreateTable(PortfolioTrend portfolio) =>
        new Table().Border(TableBorder.Rounded)
                   .ShowFooters()
                   .AddColumn(new TableColumn("Package").Footer($"Total ({portfolio.PackageCount} packages)"))
                   .AddColumn(new TableColumn("Total").RightAligned().Footer(portfolio.Total.ToString("N0")))
                   .AddColumn(new TableColumn(_view.GainHeader).RightAligned().Footer(FormatPortfolioGain(portfolio)))
                   .AddColumn(new TableColumn("vs prev").RightAligned())
                   .AddColumn(new TableColumn("Trend"));

    private static string FormatPortfolioGain(PortfolioTrend portfolio) =>
        portfolio.PackagesLeftOut == portfolio.PackageCount
            ? TrendFormatter.Missing
            : TrendFormatter.FormatSigned(portfolio.Gain);

    private string Legend(PortfolioTrend portfolio) =>
        "[grey]~ inexact baseline   - no earlier snapshot" +
        (portfolio.PackagesLeftOut > 0 ? $"   {portfolio.PackagesLeftOut} left out of the total gain[/]" : "[/]");
}
