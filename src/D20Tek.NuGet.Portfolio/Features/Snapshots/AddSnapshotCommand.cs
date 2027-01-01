using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Snapshots;

internal sealed class AddSnapshotCommand(IAnsiConsole console, AppDbContext dbContext, INuGetSearchClient client) :
    AsyncCommand<AddSnapshotCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-c|--collection-id")]
        [Description("The numeric id of the collection to snapshot.")]
        public int? CollectionId { get; set; }

        [CommandOption("-a|--all")]
        [Description("Snapshot every tracked package, whether or not it is in a collection.")]
        public bool All { get; set; }

        [CommandOption("-q|--quiet")]
        [Description("Print nothing on success and never prompt, for scheduled runs.")]
        public bool Quiet { get; set; }
    }

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;
    private readonly INuGetSearchClient _client = client;

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken token)
    {
        var startedAt = DateTime.Now;
        if (!settings.Quiet) _console.CommandHeader().Render("Add snapshot package downloads");

        var scope = SnapshotScope.Resolve(_console, settings.All, settings.CollectionId, settings.Quiet);
        var result = await scope.Bind(s => s.GetPackages(_dbContext, tracking: true))
                                .BindAsync(p => _client.RetrieveDownloadSnapshots(p))
                                .BindAsync(_dbContext.SaveDownloadResults);

        var scopeName = scope.Match(s => s.Name, _ => "invalid options");
        await _dbContext.RecordSnapshotRun(CreateRun(startedAt, scopeName, result));
        return await Task.FromResult(result).RenderDownloadResultsAsync(_console, SuccessMessage, settings.Quiet);
    }

    private static SnapshotRunEntity CreateRun(DateTime startedAt, string scope, Result<DownloadResults> result) =>
        result.Match(
            r => SnapshotRunEntity.Create(
                startedAt,
                scope,
                r.Succeeded.Length,
                r.Failed.Length,
                r.VersionsChanged,
                r.Failed.Select(e => e.Message),
                r.DataAsOf,
                r.IsStale(startedAt)),
            e => SnapshotRunEntity.Create(startedAt, scope, 0, 0, 0, e.Select(x => x.Message)));

    private static string SuccessMessage(DownloadResults results) =>
        $"Snapshot downloads saved for {results.Succeeded.Length} tracked packages " +
        $"({results.VersionsChanged} version counts changed).";
}
