using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal class EditTrackedPackageCommand(IAnsiConsole console, AppDbContext dbContext) :
    AsyncCommand<EditTrackedPackageCommand.Request>
{
    internal sealed class Request : CommandSettings
    {
        [CommandOption("-i|--id")]
        [Description("The numeric id of the tracked package to edit.")]
        public int Id { get; set; }

        [CommandOption("-p|--package-id")]
        [Description("The tracked package's NuGet package id.")]
        public string PackageId { get; set; } = "";

        [CommandOption("-o|--owner")]
        [Description("The package's nuget.org owner. Only changed when this option is given.")]
        public string? Owner { get; set; }
    }

    private readonly IAnsiConsole _console = console;
    private readonly AppDbContext _dbContext = dbContext;

    public override async Task<int> ExecuteAsync(CommandContext context, Request request, CancellationToken token)
    {
        _console.CommandHeader().Render("Edit tracked package");
        return await GetEntity(request.Id)
            .Bind(entity => GetRequestInput(request, entity)
                                .Pipe(input => EnsureNotTrackedByOther(input.PackageId, entity.Id))
                                .Bind(packageId => entity.Update(packageId))
                                .Bind(e => request.Owner is null ? e : e.SetOwner(request.Owner)))
            .BindAsync(entity => _dbContext.TrackedPackages.UpdateEntity(entity, _dbContext))
            .RenderAsync(_console, s => $"Updated tracked package: '{s.PackageId}' [Id: {s.Id}].");
    }

    private Request GetRequestInput(Request request, TrackedPackageEntity prevEntity) =>
        request.ToIdentity()
               .Iter(r => r.PackageId = _console.PromptIfDefault(
                   r.PackageId,
                   "Update NuGet package id:",
                   Globals.AppPrompt,
                   prevEntity.PackageId));

    private Result<string> EnsureNotTrackedByOther(string packageId, int id) =>
        _dbContext.IsPackageIdTrackedByOther(packageId, id)
            ? Result<string>.Failure(Errors.PackageAlreadyTracked(packageId))
            : packageId;

    private Result<TrackedPackageEntity> GetEntity(int id) =>
        _console.AskIfDefault(id, "Id of tracked package to edit:", Globals.AppPrompt)
                .Pipe(i => _dbContext.TrackedPackages.GetEntityById(i));
}
