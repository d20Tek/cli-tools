using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Collections;

[TestClass]
public class DeleteCollectionCommandTests
{

    [TestMethod]
    public async Task ExecuteAsync_WithMissingEntity_ReturnsNotFoundError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb();

        // act
        var result = await context.RunAsync(["collection", "delete", "--id", "404"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("not found", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithCollectionId_ShouldRemoveEntity()
    {
        // arrange
        var db = InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Test-Collection-1").GetValue(),
                CollectionEntity.Create("Test-Collection-2").GetValue(),
                CollectionEntity.Create("Test-Collection-3").GetValue()
            ]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "delete", "--id", "2"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("Collection deleted: 'Test-Collection-2' [Id: 2]", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithPackageSnapshots_ShouldKeepPackagesAndSnapshots()
    {
        // arrange
        var pkg1 = TestPackage.Create("Test.Package.1", 1, 2);
        var pkg2 = TestPackage.Create("Test.Package.2", 1);
        var db = InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Test-Collection-1").GetValue(),
                CollectionEntity.Create("Test-Collection-2").GetValue(),
            ],
            [pkg1, pkg2],
            [
                PackageSnapshotEntity.Create(10, pkg1, new DateOnly(2026, 12, 22)),
                PackageSnapshotEntity.Create(20, pkg2, new DateOnly(2026, 12, 22)),
            ]);
        db.ChangeTracker.Clear();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "delete", "--id", "1"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Collection deleted: 'Test-Collection-1' [Id: 1]", result.Output);
        Assert.AreEqual(2, db.TrackedPackages.Count());
        Assert.AreEqual(2, db.PackageSnapshots.Count());
        var link = db.CollectionPackages.Single();
        Assert.AreEqual(2, link.CollectionId);
        Assert.AreEqual(1, link.TrackedPackageId);
    }
}
