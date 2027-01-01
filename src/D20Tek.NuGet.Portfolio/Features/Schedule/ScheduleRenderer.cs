using D20Tek.NuGet.Portfolio.Domain;
using System.Globalization;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal static class ScheduleRenderer
{
    private const string DateTimeFormat = "yyyy-MM-dd HH:mm";

    public static void RenderSchedule(this IAnsiConsole console, ScheduleInfo schedule, DateTime nextRun) =>
        console.Write(new Grid().AddColumn(new GridColumn().NoWrap())
                                .AddColumn()
                                .ToIdentity()
                                .Iter(g => g.AddRow("[grey]Daily at[/]", Time(schedule.Time)))
                                .Iter(g => g.AddRow("[grey]Runs[/]", Markup.Escape(schedule.Command)))
                                .Iter(g => g.AddRow("[grey]Where[/]", Markup.Escape(schedule.Location)))
                                .Iter(g => g.AddRow("[grey]Next run[/]", NextRun(schedule, nextRun)))
                                .Get());

    public static void RenderNotes(this IAnsiConsole console, IEnumerable<string> notes) =>
        notes.ToList().ForEach(n => console.MarkupLine($"[yellow]Note:[/] {Markup.Escape(n)}"));

    public static void RenderRuns(this IAnsiConsole console, SnapshotRunEntity[] runs)
    {
        if (runs.Length == 0)
        {
            console.MarkupLine("[grey]No snapshot runs recorded yet.[/]");
            return;
        }

        console.RenderTableWithTitle(
            "Recent snapshot runs",
            new Table().Border(TableBorder.Rounded)
                       .AddColumns(
                           new TableColumn("Started"),
                           new TableColumn("Scope"),
                           new TableColumn("Saved").RightAligned(),
                           new TableColumn("Failed").RightAligned(),
                           new TableColumn("nuget.org data"),
                           new TableColumn("First error"))
                       .ToIdentity()
                       .Iter(t => runs.ToList().ForEach(r => t.AddRow(
                           r.StartedAt.ToString(DateTimeFormat, CultureInfo.InvariantCulture),
                           Markup.Escape(r.Scope),
                           r.Saved.ToString(CultureInfo.InvariantCulture),
                           r.Failed == 0 ? "0" : $"[red]{r.Failed}[/]",
                           DataAsOf(r),
                           FirstError(r.Errors))))
                       .Get());
    }

    // a stale run without nuget.org's timestamp was flagged because no package changed.
    private static string DataAsOf(SnapshotRunEntity run) =>
        (run.DataAsOf?.ToString(DateTimeFormat, CultureInfo.InvariantCulture), run.IsStale) switch
        {
            (string asOf, true) => $"[yellow]{asOf} stale[/]",
            (null, true) => "[yellow]no change[/]",
            (string asOf, false) => asOf,
            _ => "[grey]-[/]"
        };

    private static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static string NextRun(ScheduleInfo schedule, DateTime nextRun) =>
        schedule.Enabled
            ? nextRun.ToString(DateTimeFormat, CultureInfo.InvariantCulture)
            : "[yellow]disabled[/]";

    private static string FirstError(string? errors) =>
        errors is null ? "[grey]-[/]" : Markup.Escape(errors.Split(Environment.NewLine)[0]);
}
