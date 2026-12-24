using D20Tek.NuGet.Portfolio.Persistence;

namespace D20Tek.NuGet.Portfolio.Features.TrackedPackages;

internal static class MembershipMessages
{
    public static string Added(PackageMembership m) =>
        m.Collection is null
            ? $"Created a new tracked package: '{m.Package.PackageId}' [Id: {m.Package.Id}]."
            : m.Created
                ? $"Created a new tracked package: '{m.Package.PackageId}' [Id: {m.Package.Id}] " +
                  $"in collection '{m.Collection.Name}'."
                : $"Added '{m.Package.PackageId}' [Id: {m.Package.Id}] to collection '{m.Collection.Name}'.";

    public static string Removed(PackageMembership m) =>
        $"Removed '{m.Package.PackageId}' from collection '{m.Collection!.Name}'. Its download history is kept.";
}
