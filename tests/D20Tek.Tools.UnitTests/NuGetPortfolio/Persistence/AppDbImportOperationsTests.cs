using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Persistence;

[TestClass]
public class AppDbImportOperationsTests
{
    [TestMethod]
    public async Task ImportOwnerPackages_WithoutOwnerInSearchResult_UsesRequestedOwner()
    {
        // arrange
        var db = InMemoryDbContext.InitializeDatabase([CollectionEntity.Create("Default").GetValue()]);
        NuGetPackageDownloads[] packages = [new("Test.Package.1", [], 10, [])];

        // act
        var result = await db.ImportOwnerPackages("DarthPedro", packages, Optional<CollectionEntity>.None());

        // assert
        Assert.AreEqual(ImportStatus.Tracked, result.GetValue().Packages.Single().Status);
        Assert.AreEqual("DarthPedro", db.TrackedPackages.Single().Owner);
    }
}
