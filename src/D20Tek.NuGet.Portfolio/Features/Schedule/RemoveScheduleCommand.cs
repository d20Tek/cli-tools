namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed class RemoveScheduleCommand(IAnsiConsole console, ISnapshotScheduler scheduler) : Command
{
    private readonly IAnsiConsole _console = console;
    private readonly ISnapshotScheduler _scheduler = scheduler;

    public override int Execute(CommandContext context, CancellationToken token)
    {
        _console.CommandHeader().Render("Remove schedule");
        return _scheduler.Remove().Render(_console, RemovalMessage);
    }

    private static string RemovalMessage(ScheduleRemoval removal) =>
        removal switch
        {
            ScheduleRemoval.Removed => "Removed the daily snapshot schedule.",
            ScheduleRemoval.NotInstalled => "No daily snapshot schedule is installed, so there is nothing to remove.",
            _ => "nu-port can't edit your crontab. Run 'crontab -e' and delete the nu-port snapshot line."
        };
}
