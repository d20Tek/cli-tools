using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed class ScheduleStatusCommand(
    IAnsiConsole console,
    ISnapshotScheduler scheduler,
    AppDbContext dbContext) : Command
{
    private const int RecentRuns = 5;
    private const string NotInstalled =
        "No daily snapshot schedule is installed. Use 'schedule install' to add one.";

    private readonly IAnsiConsole _console = console;
    private readonly ISnapshotScheduler _scheduler = scheduler;
    private readonly AppDbContext _dbContext = dbContext;

    public override int Execute(CommandContext context, CancellationToken token)
    {
        _console.CommandHeader().Render("Schedule status");

        return _scheduler.GetSchedule()
                         .Iter(s => s.Iter(i => _console.RenderSchedule(i, i.NextRun(DateTime.Now))))
                         .Bind(s => _dbContext.GetRecentSnapshotRuns(RecentRuns).Map(runs => (Schedule: s, Runs: runs)))
                         .Iter(r => _console.RenderRuns(r.Runs))
                         .Render(_console, r => r.Schedule.Match(StatusMessage, () => NotInstalled));
    }

    private static string StatusMessage(ScheduleInfo schedule) =>
        schedule.Enabled
            ? "The daily snapshot schedule is installed."
            : "The daily snapshot schedule is installed but disabled.";
}
