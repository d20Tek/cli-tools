using D20Tek.NuGet.Portfolio.Features.Schedule;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

[ExcludeFromCodeCoverage]
internal sealed class FakeSnapshotScheduler : ISnapshotScheduler
{
    public Func<ScheduledRun, Result<ScheduleReceipt>> InstallResult { get; init; } =
        run => new ScheduleReceipt(new ScheduleInfo(run.Time, run.CommandLine, "Fake scheduler", true), [], false);

    public Result<Optional<ScheduleInfo>> ScheduleResult { get; init; } = Optional<ScheduleInfo>.None();

    public Result<ScheduleRemoval> RemoveResult { get; init; } = ScheduleRemoval.Removed;

    public ScheduledRun? InstalledRun { get; private set; }

    public Result<ScheduleReceipt> Install(ScheduledRun run)
    {
        InstalledRun = run;
        return InstallResult(run);
    }

    public Result<Optional<ScheduleInfo>> GetSchedule() => ScheduleResult;

    public Result<ScheduleRemoval> Remove() => RemoveResult;
}
