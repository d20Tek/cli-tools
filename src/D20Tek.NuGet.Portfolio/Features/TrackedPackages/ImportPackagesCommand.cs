using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal sealed class ImportPackagesCommand(IAnsiConsole console, AppDbContext dbContext, INuGetSearchClient client) :
    AsyncCommand<ImportPackagesCommand.Request>
{
    public sealed class Request : CommandSettings
    {
        [CommandOption("-o|--owner")]
        [Description("The nuget.org owner whose packages should be tracked.")]
        public string Owner { get; set; } = "";

        [CommandOption("-c|--collection-id")]
        [Description("The id of a collection to add all of the owner's packages to (optional).")]
        public int? CollectionId { get; set; }
    }

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;
    private readonly INuGetSearchClient _client = client;

    public override async Task<int> ExecuteAsync(CommandContext context, Request request, CancellationToken token)
    {
        _console.CommandHeader().Render("Import owner packages");
        return await request.Pipe(r => EnsureInput(r))
                            .Pipe(r => _dbContext.GetOptionalCollection(r.CollectionId)
                                .BindAsync(c => ImportPackages(r.Owner, c, token)))
                            .IterAsync(RenderImport)
                            .RenderAsync(_console, ImportSummary);
    }

    private Request EnsureInput(Identity<Request> request) =>
        request.Iter(r => r.Owner = _console.AskIfDefault(r.Owner, "Enter the nuget.org owner:", Globals.AppPrompt));

    private async Task<Result<ImportResults>> ImportPackages(
        string owner,
        Optional<CollectionEntity> collection,
        CancellationToken token) =>
        await (await _client.GetByOwnerAsync(owner, token))
            .Bind(p => p.Length == 0 ? Result<NuGetPackageDownloads[]>.Failure(Errors.OwnerHasNoPackages(owner)) : p)
            .BindAsync(p => _dbContext.ImportOwnerPackages(owner, p, collection));

    private Task RenderImport(ImportResults results) =>
        _console.ToIdentity()
                .Iter(c => c.RenderTableWithTitle("Imported packages", BuildTable(results)))
                .Pipe(_ => Task.CompletedTask);

    private static Table BuildTable(ImportResults results) =>
        new Table().Border(TableBorder.Rounded)
                   .AddColumns(
                       new TableColumn("Package Id").Width(50),
                       new TableColumn("Status").Width(20),
                       new TableColumn("Collection").Centered().Width(12))
                   .ToIdentity()
                   .Iter(t => results.Packages.ForEach(p => t.AddRow(
                       p.PackageId,
                       StatusText(p.Status),
                       p.AddedToCollection ? "[green]added[/]" : "[grey]-[/]")))
                   .Get();

    private static string StatusText(ImportStatus status) =>
        status switch
        {
            ImportStatus.Tracked => "[green]tracked[/]",
            ImportStatus.OwnerSet => "[yellow]owner set[/]",
            _ => "[grey]already tracked[/]"
        };

    private static string ImportSummary(ImportResults results) =>
        $"{results.Count(ImportStatus.Tracked)} tracked, {results.Count(ImportStatus.OwnerSet)} owner set, " +
        $"{results.Count(ImportStatus.AlreadyTracked)} already tracked" +
        (results.Collection is null ? "." : $", {results.AddedToCollection} added to '{results.Collection.Name}'.");
}
