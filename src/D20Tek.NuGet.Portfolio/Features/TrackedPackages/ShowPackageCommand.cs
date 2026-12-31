using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Domain.Trends;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.NuGet.Portfolio.Features.Helpers.Rendering;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal sealed class ShowPackageCommand(IAnsiConsole console, AppDbContext dbContext) :
    Command<ShowPackageCommand.Settings>
{
    public sealed class Settings : PackageSettings
    {
        [CommandOption("--days")]
        [Description("The number of days in the daily gains chart, from 2 to 60 (default 14).")]
        [DefaultValue(DefaultDays)]
        public int Days { get; set; } = DefaultDays;

        public override ValidationResult Validate() =>
            Days is < MinDays or > MaxDays ? ValidationResult.Error(DaysOutOfRange) : base.Validate();
    }

    private sealed record PackageDetail(TrackedPackageEntity Package, DownloadPoint[] Points, VersionPoint[] Versions);

    public const int DefaultDays = 14;
    public const int MinDays = 2;
    public const int MaxDays = 60;
    private static readonly string DaysOutOfRange = $"--days must be from {MinDays} to {MaxDays}.";
    private const int TopVersions = 5;

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override int Execute(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render("Package details");
        var reportDate = settings.Date ?? DateOnlyExtensions.Today();

        return settings.FindPackage(_dbContext, _console)
            .Bind(p => _dbContext.GetPackageHistories([p], reportDate)
                .Bind(h => _dbContext.GetVersionHistory(p.Id, reportDate)
                    .Map(v => new PackageDetail(p, h[0].Points, v))))
            .Iter(d => Render(d, settings.Days, reportDate))
            .Render(_console, d => $"Showed details for '{d.Package.PackageId}'.");
    }

    private void Render(PackageDetail detail, int days, DateOnly reportDate)
    {
        RenderSummary(detail, reportDate);
        RenderDailyGains(detail.Points, days, reportDate);
        RenderVersions(detail.Versions, reportDate);
    }

    private void RenderSummary(PackageDetail detail, DateOnly reportDate)
    {
        var day = DownloadTrendCalculator.ForPackage(detail.Points, reportDate, TrendPeriod.Day);
        var week = DownloadTrendCalculator.ForPackage(detail.Points, reportDate, TrendPeriod.Week);
        var unicode = _console.Profile.Capabilities.Unicode;
        var package = detail.Package;
        var collections = package.Collections.Select(c => c.Collection.Name).Order().ToArray();

        _console.WriteLine();
        _console.MarkupLine(
            $"[bold]{Markup.Escape(package.PackageId)}[/]  {TrendFormatter.FormatTotal(week.Latest)} total  " +
            $"{TrendFormatter.FormatGain(day.Gain)} today  {TrendFormatter.FormatGain(week.Gain)} this week  " +
            TrendFormatter.FormatChange(week.Change, unicode));
        _console.MarkupLine(
            $"[grey]Owner: {Markup.Escape(package.Owner ?? TrendFormatter.Missing)}   " +
            $"Collections: {Markup.Escape(collections.Length == 0 ? "none" : string.Join(", ", collections))}   " +
            $"Tracked since: {package.DateAdded}[/]");
    }

    private void RenderDailyGains(DownloadPoint[] points, int days, DateOnly reportDate)
    {
        var gains = DownloadTrendCalculator.GainSeries(points, reportDate, days, TrendPeriod.Day);
        var start = reportDate.AddDays(1 - days).ToString("M/d");

        _console.WriteLine();
        _console.MarkupLine($"[bold]Daily gains, last {days} days[/]");
        _console.Write(new ColumnChart(gains, startLabel: start, endLabel: reportDate.ToString("M/d")));
    }

    private void RenderVersions(VersionPoint[] versions, DateOnly reportDate)
    {
        var result = VersionTrendCalculator.ForWindow(versions, reportDate, TrendPeriod.Week);

        _console.WriteLine();
        _console.MarkupLine("[bold]Downloads by version, last 7 days[/]");
        if (result.HistoryStart is null)
        {
            _console.MarkupLine("[grey]No version history yet. snapshot add collects it.[/]");
            return;
        }

        if (!result.IsComplete)
            _console.MarkupLine($"[grey]Version history starts {result.HistoryStart}; gains are shown from then.[/]");

        if (result.Gains.Length == 0)
        {
            _console.MarkupLine("[grey]No version downloads in this period.[/]");
            return;
        }

        var bars = VersionTrendCalculator.TopWithOther(result.Gains, TopVersions).Select(v => (v.Version, v.Gain));
        _console.Write(GainBars.Create([.. bars], _console.Profile.Width, _console.Profile.Capabilities.Unicode));
    }
}
