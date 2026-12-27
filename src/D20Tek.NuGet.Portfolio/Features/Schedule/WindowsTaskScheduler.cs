using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.Common.Services;
using System.Globalization;
using System.Xml.Linq;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed class WindowsTaskScheduler(IProcessRunner runner, IFileSystemAdapter files, ScheduleHost host) :
    ISnapshotScheduler
{
    public const string TaskName = "nu-port daily snapshot";
    private const string SchTasks = "schtasks.exe";
    private const string Headless = "--headless ";
    private static readonly XNamespace _ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    private readonly IProcessRunner _runner = runner;
    private readonly IFileSystemAdapter _files = files;
    private readonly ScheduleHost _host = host;

    private static string Location => $"Task Scheduler: \\{TaskName}";

    public Result<ScheduleReceipt> Install(ScheduledRun run) =>
        Try.Run(() =>
        {
            var path = Path.Combine(_host.TempFolder, $"nu-port-task-{Guid.NewGuid():N}.xml");
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _host.TimeZone));
            _files.WriteAllText(path, BuildTaskXml(run, today, _host.TimeZone));
            try
            {
                return _runner.RunTool(SchTasks, "/Create", "/TN", TaskName, "/XML", path, "/F")
                              .Map(_ => new ScheduleReceipt(
                                  new ScheduleInfo(run.Time, run.CommandLine, Location, true),
                                  Notes(run),
                                  false));
            }
            finally
            {
                _files.DeleteFile(path);
            }
        });

    public Result<Optional<ScheduleInfo>> GetSchedule() =>
        Try.Run<ProcessResult>(() => _runner.Run(SchTasks, ["/Query", "/TN", TaskName, "/XML"]))
           .Bind(r => r.ExitCode == 0
                ? ParseTaskXml(r.Output, _host.TimeZone, DateTime.UtcNow).Map(Optional<ScheduleInfo>.Some)
                : Optional<ScheduleInfo>.None());

    public Result<ScheduleRemoval> Remove() =>
        GetSchedule().Bind(s => s.Match(
            _ => _runner.RunTool(SchTasks, "/Delete", "/TN", TaskName, "/F").Map(_ => ScheduleRemoval.Removed),
            () => ScheduleRemoval.NotInstalled));

    internal static string BuildTaskXml(ScheduledRun run, DateOnly startDate, TimeZoneInfo zone) =>
        // no XML declaration: schtasks rejects one that names UTF-8, and the adapter writes UTF-8.
        new XDocument(
            new XElement(_ns + "Task",
                new XAttribute("version", "1.2"),
                new XElement(_ns + "RegistrationInfo",
                    new XElement(_ns + "Description", "Saves the daily nu-port download snapshot."),
                    new XElement(_ns + "URI", $"\\{TaskName}")),
                new XElement(_ns + "Triggers",
                    new XElement(_ns + "CalendarTrigger",
                        new XElement(_ns + "StartBoundary", StartBoundary(startDate, run.Time, zone)),
                        new XElement(_ns + "Enabled", "true"),
                        new XElement(_ns + "ScheduleByDay", new XElement(_ns + "DaysInterval", "1")))),
                new XElement(_ns + "Principals",
                    new XElement(_ns + "Principal",
                        new XAttribute("id", "Author"),
                        new XElement(_ns + "LogonType", "InteractiveToken"),
                        new XElement(_ns + "RunLevel", "LeastPrivilege"))),
                new XElement(_ns + "Settings",
                    new XElement(_ns + "MultipleInstancesPolicy", "IgnoreNew"),
                    new XElement(_ns + "DisallowStartIfOnBatteries", "false"),
                    new XElement(_ns + "StopIfGoingOnBatteries", "false"),
                    new XElement(_ns + "StartWhenAvailable", "true"),
                    new XElement(_ns + "RunOnlyIfNetworkAvailable", "true"),
                    new XElement(_ns + "ExecutionTimeLimit", "PT30M"),
                    new XElement(_ns + "Enabled", "true")),
                new XElement(_ns + "Actions",
                    new XAttribute("Context", "Author"),
                    new XElement(_ns + "Exec",
                        new XElement(_ns + "Command", "conhost.exe"),
                        new XElement(_ns + "Arguments", Headless + run.CommandLine))))).ToString();

    internal static Result<ScheduleInfo> ParseTaskXml(string xml, TimeZoneInfo zone, DateTime utcNow) =>
        Try.Run<ScheduleInfo>(() =>
        {
            var task = XDocument.Parse(xml).Root!;
            var start = task.Descendants(_ns + "StartBoundary").First().Value;
            var arguments = task.Descendants(_ns + "Arguments").FirstOrDefault()?.Value ?? string.Empty;
            var command = task.Descendants(_ns + "Command").First().Value;
            var enabled = task.Element(_ns + "Settings")?.Element(_ns + "Enabled")?.Value != "false";

            return new ScheduleInfo(
                ReadStartTime(start, zone, utcNow),
                arguments.StartsWith(Headless, StringComparison.Ordinal)
                    ? arguments[Headless.Length..]
                    : $"{command} {arguments}".Trim(),
                Location,
                enabled);
        })
        .Match(Result<ScheduleInfo>.Success, _ => Result<ScheduleInfo>.Failure(Errors.ScheduleDefinitionUnreadable));

    // the offset is required: some Windows builds read a start time without one as UTC, not local time.
    // A task with an offset keeps the same UTC time all year, so its clock time moves when daylight saving changes.
    private static string StartBoundary(DateOnly date, TimeOnly time, TimeZoneInfo zone) =>
        new DateTimeOffset(date.ToDateTime(time), zone.GetUtcOffset(date.ToDateTime(time)))
            .ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    // a start time with an offset is shown as today's local clock time; one without is local already.
    private static TimeOnly ReadStartTime(string start, TimeZoneInfo zone, DateTime utcNow)
    {
        if (!HasOffset(start)) return TimeOnly.FromDateTime(DateTime.Parse(start, CultureInfo.InvariantCulture));

        var utcTime = TimeOnly.FromDateTime(DateTimeOffset.Parse(start, CultureInfo.InvariantCulture).UtcDateTime);
        var todaysRun = DateOnly.FromDateTime(utcNow).ToDateTime(utcTime);
        return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(todaysRun, zone));
    }

    private static bool HasOffset(string start) => start.AsSpan(start.IndexOf('T') + 1).IndexOfAny("Z+-") >= 0;

    private IReadOnlyList<string> Notes(ScheduledRun run) =>
        run.Database is { } database && !string.Equals(database, _host.UserDatabase, StringComparison.OrdinalIgnoreCase)
            ? [$"NU_PORT_DB is set only in this shell, so the task will use the default database. " +
               $"To use '{database}', set NU_PORT_DB as a user environment variable."]
            : [];
}
