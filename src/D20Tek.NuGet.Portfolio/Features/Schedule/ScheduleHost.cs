using D20Tek.NuGet.Portfolio.Persistence;
using System.Diagnostics.CodeAnalysis;

namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed record ScheduleHost(
    string? ProcessPath,
    string ConfigFolder,
    string TempFolder,
    string? Database,
    string? UserDatabase,
    string? DotNetRoot,
    TimeZoneInfo TimeZone)
{
    [ExcludeFromCodeCoverage]
    public static ScheduleHost Current() =>
        new(Environment.ProcessPath,
            Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } config
                ? config
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config"),
            Path.GetTempPath(),
            Environment.GetEnvironmentVariable(DatabaseLocation.OverrideVariable),
            Environment.GetEnvironmentVariable(DatabaseLocation.OverrideVariable, EnvironmentVariableTarget.User),
            Environment.GetEnvironmentVariable("DOTNET_ROOT"),
            TimeZoneInfo.Local);
}
