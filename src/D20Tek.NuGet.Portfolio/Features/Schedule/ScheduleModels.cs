namespace D20Tek.NuGet.Portfolio.Features.Schedule;

internal sealed record ScheduledRun(string ProgramPath, TimeOnly Time, string? Database, string? DotNetRoot)
{
    public const string Arguments = "snapshot add --all --quiet";

    public static readonly TimeOnly DefaultTime = new(12, 10);

    public string CommandLine => $"\"{ProgramPath}\" {Arguments}";
}

internal sealed record ScheduleInfo(TimeOnly Time, string Command, string Location, bool Enabled)
{
    public DateTime NextRun(DateTime now) =>
        now.Date.Add(Time.ToTimeSpan()) is var today && today > now ? today : today.AddDays(1);
}

internal sealed record ScheduleReceipt(ScheduleInfo Schedule, IReadOnlyList<string> Notes, bool Manual);

internal enum ScheduleRemoval
{
    Removed,
    NotInstalled,
    Manual
}
