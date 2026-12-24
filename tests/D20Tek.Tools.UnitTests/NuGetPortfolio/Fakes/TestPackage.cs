using D20Tek.NuGet.Portfolio.Domain;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

internal static class TestPackage
{
    public static TrackedPackageEntity Create(string packageId, params int[] collectionIds) =>
        TrackedPackageEntity.Create(packageId).GetValue().ToIdentity()
            .Iter(p => collectionIds.ForEach(id => p.AddToCollection(id).GetValue()))
            .Get();
}
