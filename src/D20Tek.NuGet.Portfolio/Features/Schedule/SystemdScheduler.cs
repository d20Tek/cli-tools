using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.Common.Services;
using System.Globalization;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed class SystemdScheduler(IProcessRunner runner, IFileSystemAdapter files, ScheduleHost host) :
    ISnapshotScheduler
{
    public const string UnitName = "nu-port-snapshot";
    private const string SystemCtl = "systemctl";
    private const string ExecStart = "ExecStart=";
    private const string OnCalendar = "OnCalendar=*-*-* ";
    private const string LingerNote =
        "User timers run only while you are logged in. To run it when you are not, run: loginctl enable-linger";

    private readonly IProcessRunner _runner = runner;
    private readonly IFileSystemAdapter _files = files;

    private string Folder { get; } = Path.Combine(host.ConfigFolder, "systemd", "user");

    private string ServicePath => Path.Combine(Folder, $"{UnitName}.service");

    private string TimerPath => Path.Combine(Folder, $"{UnitName}.timer");

    private string Location => $"systemd user timer: {TimerPath}";

    public Result<ScheduleReceipt> Install(ScheduledRun run) =>
        Try.Run(() =>
        {
            _files.EnsureFolderExists(Folder);
            _files.WriteAllText(ServicePath, BuildService(run));
            _files.WriteAllText(TimerPath, BuildTimer(run.Time));
            return Result<ScheduleReceipt>.Success(new(
                new ScheduleInfo(run.Time, run.CommandLine, Location, true),
                [LingerNote],
                false));
        })
        .Bind(r => _runner.RunTool(SystemCtl, "--user", "daemon-reload").Map(_ => r))
        .Bind(r => _runner.RunTool(SystemCtl, "--user", "enable", "--now", $"{UnitName}.timer").Map(_ => r));

    public Result<Optional<ScheduleInfo>> GetSchedule() =>
        _files.Exists(TimerPath)
            ? Try.Run(() => ParseUnits(_files.ReadAllText(TimerPath), _files.ReadAllText(ServicePath)))
                 .Bind(info => Try.Run<ProcessResult>(() => _runner.Run(SystemCtl, IsEnabledArguments))
                     .Map(r => Optional<ScheduleInfo>.Some(info with { Enabled = r.ExitCode == 0 })))
            : Optional<ScheduleInfo>.None();

    public Result<ScheduleRemoval> Remove() =>
        _files.Exists(TimerPath)
            ? _runner.RunTool(SystemCtl, "--user", "disable", "--now", $"{UnitName}.timer")
                     .Bind(_ => Try.Run<string>(() =>
                     {
                         _files.DeleteFile(TimerPath);
                         _files.DeleteFile(ServicePath);
                         return string.Empty;
                     }))
                     .Bind(_ => _runner.RunTool(SystemCtl, "--user", "daemon-reload"))
                     .Map(_ => ScheduleRemoval.Removed)
            : ScheduleRemoval.NotInstalled;

    private static string[] IsEnabledArguments => ["--user", "is-enabled", "--quiet", $"{UnitName}.timer"];

    internal static string BuildService(ScheduledRun run) =>
        string.Join('\n',
        [
            "[Unit]",
            "Description=nu-port daily download snapshot",
            "",
            "[Service]",
            "Type=oneshot",
            .. EnvironmentLine("NU_PORT_DB", run.Database),
            .. EnvironmentLine("DOTNET_ROOT", run.DotNetRoot),
            $"{ExecStart}{run.CommandLine}",
            ""
        ]);

    internal static string BuildTimer(TimeOnly time) =>
        string.Join('\n',
        [
            "[Unit]",
            "Description=Runs the nu-port daily download snapshot",
            "",
            "[Timer]",
            $"{OnCalendar}{time.ToString("HH:mm", CultureInfo.InvariantCulture)}:00",
            "Persistent=true",
            "",
            "[Install]",
            "WantedBy=timers.target",
            ""
        ]);

    internal Result<ScheduleInfo> ParseUnits(string timer, string service) =>
        (FindValue(timer, OnCalendar), FindValue(service, ExecStart)) switch
        {
            ({ } time, { } command) when TimeOnly.TryParseExact(
                time, "HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) =>
                new ScheduleInfo(parsed, command, Location, true),
            _ => Result<ScheduleInfo>.Failure(Errors.ScheduleDefinitionUnreadable)
        };

    private static string[] EnvironmentLine(string name, string? value) =>
        value is null ? [] : [$"Environment=\"{name}={value}\""];

    private static string? FindValue(string unit, string prefix) =>
        unit.Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];
}
