using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.Common.Services;
using System.Globalization;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed class InstallScheduleCommand(
    IAnsiConsole console,
    ISnapshotScheduler scheduler,
    ScheduleHost host,
    IFileSystemAdapter files) : Command<InstallScheduleCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-t|--time")]
        [Description("The time of day to run, in 24-hour local time, e.g. 12:10 or 18:30. Defaults to 12:10.")]
        public string? Time { get; set; }

        public TimeOnly RunTime => ParseTime(Time) ?? ScheduledRun.DefaultTime;

        public override ValidationResult Validate() =>
            Time is null || ParseTime(Time) is not null
                ? ValidationResult.Success()
                : ValidationResult.Error("--time must be a 24-hour time, such as 12:10 or 18:30.");

        private static readonly string[] _timeFormats = ["H:mm", "HH:mm"];

        private static TimeOnly? ParseTime(string? time) =>
            TimeOnly.TryParseExact(time, _timeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? t
                : null;
    }

    private const string ToolStoreFolder = ".store";

    private readonly IAnsiConsole _console = console;
    private readonly ISnapshotScheduler _scheduler = scheduler;
    private readonly ScheduleHost _host = host;
    private readonly IFileSystemAdapter _files = files;

    public override int Execute(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render("Install schedule");

        return GetProgramPath(_host.ProcessPath)
            .Iter(WarnIfNotInstalledTool)
            .Map(path => new ScheduledRun(path, settings.RunTime, _host.Database, _host.DotNetRoot))
            .Bind(_scheduler.Install)
            .Iter(RenderReceipt)
            .Render(_console, SuccessMessage);
    }

    private static Result<string> GetProgramPath(string? processPath) =>
        processPath switch
        {
            null or "" => Result<string>.Failure(Errors.ScheduleProgramUnknown),
            _ when Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
                => Result<string>.Failure(Errors.ScheduleNeedsAppHost),
            _ => processPath
        };

    private void WarnIfNotInstalledTool(string path)
    {
        if (_files.FolderExists(Path.Combine(Path.GetDirectoryName(path)!, ToolStoreFolder))) return;

        _console.MarkupLine(
            $"[yellow]Warning:[/] nu-port is running from '{Markup.Escape(path)}', which is not an installed " +
            "dotnet tool. The schedule stops working if that file moves, so install the tool and run " +
            "'schedule install' from it.");
    }

    private void RenderReceipt(ScheduleReceipt receipt)
    {
        if (receipt.Manual)
        {
            _console.MarkupLine($"[yellow]{Markup.Escape(receipt.Notes[0])}[/]");
            _console.WriteLine();
            _console.MarkupLine($"    {Markup.Escape(receipt.Schedule.Command)}");
            _console.WriteLine();
            return;
        }

        _console.RenderSchedule(receipt.Schedule, receipt.Schedule.NextRun(DateTime.Now));
        _console.RenderNotes(receipt.Notes);
    }

    private static string SuccessMessage(ScheduleReceipt receipt) =>
        receipt.Manual
            ? "Add the line above to your crontab to finish."
            : $"Daily snapshot scheduled at {receipt.Schedule.Time.ToString("HH:mm", CultureInfo.InvariantCulture)}.";
}
