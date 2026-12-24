using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.TrackedPackages;

[TestClass]
public class DeleteTrackedPackageCommandTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithMissingEntity_ReturnsNotFoundError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb();

        // act
        var result = await context.RunAsync(["package", "delete", "--id", "404"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("not found", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithPackageId_ShouldRemoveEntity()
    {
        // arrange
        var db = InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Test-Collection-1").GetValue(),
                CollectionEntity.Create("Test-Collection-2").GetValue(),
            ],
            [
                TestPackage.Create("Test.Package.1", 1),
                TestPackage.Create("Test.Package.2", 1),
                TestPackage.Create("Test.Package.3", 1),
                TestPackage.Create("Test.Package.4", 2),
            ]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "delete", "--id", "3"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("Tracked package deleted: 'Test.Package.3' [Id: 3]", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithSnapshots_ShouldRemovePackageAndSnapshots()
    {
        // arrange
        var pkg1 = TestPackage.Create("Test.Package.1", 1);
        var pkg2 = TestPackage.Create("Test.Package.2", 1);
        var db = InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Test-Collection-1").GetValue(),
            ],
            [pkg1, pkg2],
            [
                PackageSnapshotEntity.Create(10, pkg1, new DateOnly(2026, 12, 21)),
                PackageSnapshotEntity.Create(12, pkg1, new DateOnly(2026, 12, 22)),
                PackageSnapshotEntity.Create(20, pkg2, new DateOnly(2026, 12, 22)),
            ]);
        db.PackageVersionSnapshots.AddRange(
            PackageVersionSnapshotEntity.Create(pkg1, "1.0.0", new DateOnly(2026, 12, 22), 12),
            PackageVersionSnapshotEntity.Create(pkg2, "2.0.0", new DateOnly(2026, 12, 22), 20));
        db.SaveChanges();
        db.ChangeTracker.Clear();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "delete", "--id", "1"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Tracked package deleted: 'Test.Package.1' [Id: 1]", result.Output);
        Assert.AreEqual(1, db.TrackedPackages.Count());
        Assert.AreEqual(1, db.PackageSnapshots.Count());
        Assert.AreEqual(2, db.PackageSnapshots.Single().TrackedPackageId);
        Assert.AreEqual(2, db.PackageVersionSnapshots.Single().TrackedPackageId);
    }
}
