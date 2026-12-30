using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal class PackageSettings : CommandSettings
{
    [CommandOption("-p|--package-id")]
    [Description("The NuGet package id to show (case-insensitive).")]
    public string? PackageId { get; set; }

    [CommandOption("-i|--id")]
    [Description("The numeric id of the tracked package to show.")]
    public int? Id { get; set; }

    [CommandOption("-d|--date")]
    [Description("The day to report on. Defaults to today.")]
    public DateOnly? Date { get; set; }

    public override ValidationResult Validate() =>
        PackageId is not null && Id is not null
            ? ValidationResult.Error("Use either --package-id or --id, not both.")
            : ValidationResult.Success();

    public Result<TrackedPackageEntity> FindPackage(AppDbContext dbContext, IAnsiConsole console) =>
        Id is int id
            ? dbContext.GetTrackedPackageDetails(id)
            : dbContext.GetTrackedPackageDetails(
                console.AskIfDefault(PackageId ?? "", "Enter the NuGet package id:", Globals.AppPrompt));
}
