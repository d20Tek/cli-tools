using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.Common.Services;
using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal interface ISnapshotScheduler
{
    Result<ScheduleReceipt> Install(ScheduledRun run);

    Result<Optional<ScheduleInfo>> GetSchedule();

    Result<ScheduleRemoval> Remove();
}

internal enum SchedulePlatform
{
    Windows,
    Linux,
    MacOS
}

internal static class SnapshotScheduler
{
    [ExcludeFromCodeCoverage]
    public static SchedulePlatform CurrentPlatform =>
        OperatingSystem.IsWindows() ? SchedulePlatform.Windows
            : OperatingSystem.IsLinux() ? SchedulePlatform.Linux
            : SchedulePlatform.MacOS;

    public static ISnapshotScheduler Create(
        SchedulePlatform platform,
        IProcessRunner runner,
        IFileSystemAdapter files,
        ScheduleHost host) =>
        platform switch
        {
            SchedulePlatform.Windows => new WindowsTaskScheduler(runner, files, host),
            SchedulePlatform.Linux => new SystemdScheduler(runner, files, host),
            _ => new CronScheduler(runner)
        };

    public static Result<string> RunTool(this IProcessRunner runner, string fileName, params string[] arguments) =>
        Try.Run<ProcessResult>(() => runner.Run(fileName, arguments))
           .Bind(r => r.ExitCode == 0
                ? Result<string>.Success(r.Output)
                : Result<string>.Failure(Errors.SchedulerCommandFailed(
                    $"{fileName} {string.Join(' ', arguments)}",
                    r.ExitCode,
                    string.IsNullOrWhiteSpace(r.Error) ? r.Output : r.Error)));
}
