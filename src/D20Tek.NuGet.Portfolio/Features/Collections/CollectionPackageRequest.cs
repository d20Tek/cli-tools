namespace D20Tek.NuGet.Portfolio.Features.Collections;

internal sealed class CollectionPackageRequest : CommandSettings
{
    [CommandOption("-i|--id")]
    [Description("The id of the collection.")]
    public int Id { get; set; }

    [CommandOption("-p|--package-id")]
    [Description("The NuGet package id.")]
    public string PackageId { get; set; } = "";

    public CollectionPackageRequest EnsureInput(IAnsiConsole console) =>
        this.ToIdentity()
            .Iter(r => r.Id = console.AskIfDefault(r.Id, "Enter the collection id:", Globals.AppPrompt))
            .Iter(r => r.PackageId = console.AskIfDefault(r.PackageId, "Enter the NuGet package id:", Globals.AppPrompt))
            .Get();
}
