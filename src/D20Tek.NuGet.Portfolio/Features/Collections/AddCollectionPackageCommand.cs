using D20Tek.NuGet.Portfolio.Features.TrackedPackages;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.Collections;

internal sealed class AddCollectionPackageCommand(IAnsiConsole console, AppDbContext dbContext) :
    AsyncCommand<CollectionPackageRequest>
{
    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override async Task<int> ExecuteAsync(
        CommandContext context,
        CollectionPackageRequest request,
        CancellationToken token)
    {
        _console.CommandHeader().Render("Add package to collection");
        return await request.EnsureInput(_console)
                            .Pipe(r => _dbContext.TrackPackage(r.PackageId, r.Id))
                            .RenderAsync(_console, MembershipMessages.Added);
    }
}
