using D20Tek.NuGet.Portfolio.Abstractions;
using System.Globalization;
using System.Text.RegularExpressions;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed class CronScheduler(IProcessRunner runner) : ISnapshotScheduler
{
    private const string Location = "crontab";
    private const string AddNote = "nu-port can't install the schedule on this system. Run 'crontab -e' and add:";

    private static readonly Regex _cronLine = new(
        @"^(?<minute>[0-5]?\d) (?<hour>[01]?\d|2[0-3]) \* \* \* (?<command>.*snapshot add --all --quiet.*)$",
        RegexOptions.CultureInvariant);

    private readonly IProcessRunner _runner = runner;

    public Result<ScheduleReceipt> Install(ScheduledRun run) =>
        new ScheduleReceipt(
            new ScheduleInfo(run.Time, BuildLine(run), Location, false),
            [AddNote, BuildLine(run)],
            true);

    public Result<Optional<ScheduleInfo>> GetSchedule() =>
        Try.Run<ProcessResult>(() => _runner.Run("crontab", ["-l"]))
           .Map(r => r.ExitCode == 0 ? FindEntry(r.Output) : Optional<ScheduleInfo>.None());

    public Result<ScheduleRemoval> Remove() =>
        GetSchedule().Map(s => s.Match(_ => ScheduleRemoval.Manual, () => ScheduleRemoval.NotInstalled));

    internal static string BuildLine(ScheduledRun run) =>
        $"{run.Time.Minute} {run.Time.Hour} * * * " +
        EnvironmentPrefix("NU_PORT_DB", run.Database) +
        EnvironmentPrefix("DOTNET_ROOT", run.DotNetRoot) +
        run.CommandLine;

    internal static Optional<ScheduleInfo> FindEntry(string crontab) =>
        crontab.Split('\n')
               .Select(line => _cronLine.Match(line.Trim()))
               .FirstOrDefault(m => m.Success) is { } match
            ? Optional<ScheduleInfo>.Some(new ScheduleInfo(
                new TimeOnly(Number(match, "hour"), Number(match, "minute")),
                match.Groups["command"].Value,
                Location,
                true))
            : Optional<ScheduleInfo>.None();

    private static string EnvironmentPrefix(string name, string? value) =>
        value is null ? string.Empty : $"{name}=\"{value}\" ";

    private static int Number(Match match, string group) =>
        int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
}
