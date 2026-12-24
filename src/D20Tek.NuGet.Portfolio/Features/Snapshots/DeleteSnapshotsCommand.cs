using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Snapshots;

internal sealed class DeleteSnapshotsCommand(IAnsiConsole console, AppDbContext dbContext) :
    AsyncCommand<DeleteSnapshotsCommand.Settings>
{
    public sealed class Settings : CommandSettings
    {
        [CommandOption("-c|--collection-id")]
        [Description("The numeric id of the collection to delete download snapshots for.")]
        public int CollectionId { get; set; }

        [CommandOption("-d|--date")]
        [Description("Deletes a download snapshot for a partiular day.")]
        public DateOnly Date { get; set; }
    }

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken token)
    {
        _console.CommandHeader().Render("Delete tracked package");
        return await settings.Pipe(s => EnsureIdInput(s))
                             .Pipe(s => _dbContext.Collections.GetEntityById(s.CollectionId)
                                 .BindAsync(c => _dbContext.DeleteSnapshotsByDate(c.Id, s.Date))
                                 .RenderAsync(_console, c => DeletedMessage(c, s.Date)));
    }

    private static string DeletedMessage(int count, DateOnly date) =>
        $"{count} snapshots deleted for: '{date}'. Snapshots belong to their packages, so they are removed " +
        $"from every collection that includes those {count} packages.";

    private Settings EnsureIdInput(Identity<Settings> settings) =>
        settings.Iter(r => r.CollectionId = _console.AskIfDefault(
                    r.CollectionId,
                    "Enter the collection id:",
                    Globals.AppPrompt))
                .Iter(r => r.Date = _console.PromptIfDefault(
                    r.Date,
                    "Enter snapshot date to delete:",
                    Globals.AppPrompt,
                    DateOnlyExtensions.Today()));
}
