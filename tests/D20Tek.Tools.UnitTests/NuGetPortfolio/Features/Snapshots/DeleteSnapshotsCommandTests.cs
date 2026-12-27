using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Snapshots;

[TestClass]
public class DeleteSnapshotsCommandTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithMissingCollectionId_ReturnsNotFoundError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb();

        // act
        var result = await context.RunAsync(["snapshot", "delete", "-c", "404", "-d", "7/15/2025"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("not found", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithMissingSnapshotDate_ShouldRemoveNoEntities()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.5", 2);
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
            ],
            [
                PackageSnapshotEntity.Create(10, pkg)
            ]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["snapshot", "delete", "-c", "2", "-d", "7/15/2000"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("0 snapshots deleted", result.Output);
        Assert.AreEqual(1, db.PackageSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_FromOtherCollectionWithSnapshotDate_ShouldRemoveNoEntities()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.5", 2);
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
            ],
            [
                PackageSnapshotEntity.Create(10, pkg)
            ]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        var today = DateOnly.FromDateTime(DateTime.Today).ToShortDateString();

        // act
        var result = await context.RunAsync(["snapshot", "delete", "-c", "1", "-d", today]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("0 snapshots deleted", result.Output);
        Assert.AreEqual(1, db.PackageSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithSnapshotDate_ShouldRemoveEntities()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.5", 2);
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
            ],
            [
                PackageSnapshotEntity.Create(10, pkg)
            ]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        var today = DateOnly.FromDateTime(DateTime.Today).ToShortDateString();

        // act
        var result = await context.RunAsync(["snapshot", "delete", "-c", "2", "-d", today]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("1 snapshots deleted", result.Output);
        Assert.Contains("Snapshots belong to their", result.Output);
        Assert.AreEqual(0, db.PackageSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithVersionSnapshots_ShouldRemoveThatDaysVersionRows()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Test-Collection-1").GetValue()],
            [pkg],
            [PackageSnapshotEntity.Create(10, pkg)]);
        db.PackageVersionSnapshots.AddRange(
            PackageVersionSnapshotEntity.Create(pkg, "1.0.0", today, 4),
            PackageVersionSnapshotEntity.Create(pkg, "1.1.0", today, 6),
            PackageVersionSnapshotEntity.Create(pkg, "1.0.0", today.AddDays(-1), 3));
        db.SaveChanges();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["snapshot", "delete", "-c", "1", "-d", today.ToShortDateString()]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("1 snapshots deleted", result.Output);
        Assert.AreEqual(0, db.PackageSnapshots.Count());
        Assert.AreEqual(today.AddDays(-1), db.PackageVersionSnapshots.Single().SnapshotDate);
    }
}
