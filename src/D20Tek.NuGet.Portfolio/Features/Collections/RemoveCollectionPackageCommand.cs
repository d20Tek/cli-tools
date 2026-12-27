using D20Tek.NuGet.Portfolio.Features.TrackedPackages;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Collections;

internal sealed class RemoveCollectionPackageCommand(IAnsiConsole console, AppDbContext dbContext) :
    AsyncCommand<CollectionPackageRequest>
{
    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CollectionPackageRequest request,
        CancellationToken token)
    {
        _console.CommandHeader().Render("Remove package from collection");
        return await request.EnsureInput(_console)
                            .Pipe(r => _dbContext.RemovePackageFromCollection(r.PackageId, r.Id))
                            .RenderAsync(_console, MembershipMessages.Removed);
    }
}
