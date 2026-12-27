using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;

namespace D20Tek.NuGet.Portfolio.Persistence;

internal enum ImportStatus { Tracked, OwnerSet, AlreadyTracked }

internal sealed record ImportedPackage(string PackageId, ImportStatus Status, bool AddedToCollection);

internal sealed record ImportResults(ImportedPackage[] Packages, CollectionEntity? Collection)
{
    public int Count(ImportStatus status) => Packages.Count(p => p.Status == status);

    public int AddedToCollection => Packages.Count(p => p.AddedToCollection);
}

internal static class AppDbImportOperations
{
    public static async Task<Result<ImportResults>> ImportOwnerPackages(
        this AppDbContext context,
        string owner,
        NuGetPackageDownloads[] packages,
        Optional<CollectionEntity> collection) =>
        await TryAsync.RunAsync(async () =>
        {
            var tracked = context.TrackedPackages.Include(p => p.Collections)
                                                 .ToDictionary(p => p.PackageId, StringComparer.OrdinalIgnoreCase);
            var imported = packages.Select(p => context.ImportPackage(tracked, p, owner, collection)).ToArray();

            await context.SaveChangesAsync();
            return Result<ImportResults>.Success(new(imported, collection.ToObj()));
        });

    private static ImportedPackage ImportPackage(
        this AppDbContext context,
        Dictionary<string, TrackedPackageEntity> tracked,
        NuGetPackageDownloads package,
        string owner,
        Optional<CollectionEntity> collection)
    {
        // store the owner as nuget.org spells it, not as it was typed.
        var ownerName = package.Owners.FirstOrDefault(o => string.Equals(o, owner, StringComparison.OrdinalIgnoreCase))
                        ?? owner;

        var (entity, status) = tracked.TryGetValue(package.PackageId, out var existing)
            ? (existing, existing.Owner is null ? ImportStatus.OwnerSet : ImportStatus.AlreadyTracked)
            : (TrackedPackageEntity.Create(package.PackageId).GetValue(), ImportStatus.Tracked);

        if (status != ImportStatus.AlreadyTracked) entity.SetOwner(ownerName).GetValue();
        if (status == ImportStatus.Tracked) context.TrackedPackages.Add(entity);

        var added = collection.Match(
            c => !entity.IsInCollection(c.Id) && entity.AddToCollection(c.Id).IsSuccess,
            () => false);
        return new ImportedPackage(entity.PackageId, status, added);
    }
}
