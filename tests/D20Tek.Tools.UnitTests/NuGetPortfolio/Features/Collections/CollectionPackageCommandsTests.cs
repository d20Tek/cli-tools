using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Collections;

[TestClass]
public class CollectionPackageCommandsTests
{
    [TestMethod]
    public async Task AddPackage_WithTrackedPackage_AddsLinkOnly()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "add-package", "--id", "2", "--package-id", "test.package.1"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Added 'Test.Package.1' [Id: 1] to collection 'Blazor'.", result.Output);
        Assert.AreEqual(2, db.TrackedPackages.Count());
        Assert.IsTrue(db.CollectionPackages.Any(c => c.CollectionId == 2 && c.TrackedPackageId == 1));
    }

    [TestMethod]
    public async Task AddPackage_WithUntrackedPackage_TracksAndAddsPackage()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "add-pkg", "-i", "2", "-p", "New.Package"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Created a new tracked package: 'New.Package' [Id: 3] in collection", result.Output);
        Assert.IsTrue(db.CollectionPackages.Any(c => c.CollectionId == 2 && c.TrackedPackageId == 3));
    }

    [TestMethod]
    public async Task AddPackage_WithPromptedInput_AddsPackage()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Console.TestInput.PushTextWithEnter("2");
        context.Console.TestInput.PushTextWithEnter("Test.Package.1");

        // act
        var result = await context.RunAsync(["collection", "add-package"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Added 'Test.Package.1' [Id: 1] to collection 'Blazor'.", result.Output);
    }

    [TestMethod]
    public async Task AddPackage_WithMissingCollection_ReturnsNotFoundError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "add-package", "--id", "404", "--package-id", "New.Package"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("CollectionEntity with id=404 was not found", result.Output);
        Assert.AreEqual(2, db.TrackedPackages.Count());
    }

    [TestMethod]
    public async Task RemovePackage_InTwoCollections_KeepsPackageAndOtherLink()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "remove-package", "--id", "1", "--package-id", "Test.Package.2"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Removed 'Test.Package.2' from collection 'Default'.", result.Output);
        Assert.Contains("history is kept.", result.Output);
        Assert.AreEqual(2, db.TrackedPackages.Count());
        Assert.AreEqual(1, db.PackageSnapshots.Count());
        Assert.IsFalse(db.CollectionPackages.Any(c => c.CollectionId == 1 && c.TrackedPackageId == 2));
        Assert.IsTrue(db.CollectionPackages.Any(c => c.CollectionId == 2 && c.TrackedPackageId == 2));
    }

    [TestMethod]
    public async Task RemovePackage_NotInCollection_ReturnsNotFoundError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "rm-pkg", "--id", "2", "--package-id", "Test.Package.1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("'Test.Package.1' is not in the collection with id=2", result.Output);
    }

    [TestMethod]
    public async Task RemovePackage_NotTracked_ReturnsNotFoundError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "remove-package", "--id", "1", "--package-id", "Unknown"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("The package 'Unknown' is not tracked.", result.Output);
    }

    [TestMethod]
    public async Task RemovePackage_WithMissingCollection_ReturnsNotFoundError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["collection", "remove-package", "--id", "404", "--package-id", "Test.Package.1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("CollectionEntity with id=404 was not found", result.Output);
    }

    [TestMethod]
    public async Task PackageInTwoCollections_ShowsSameSnapshotInBoth_AndSurvivesCollectionDelete()
    {
        // arrange
        var db = CreateDatabase();

        // act
        var first = await CommandAppContextFactory.CreateWithMemoryDb(db).RunAsync(["snapshot", "today", "-c", "1"]);
        var second = await CommandAppContextFactory.CreateWithMemoryDb(db).RunAsync(["snapshot", "today", "-c", "2"]);
        var deleted = await CommandAppContextFactory.CreateWithMemoryDb(db).RunAsync(["collection", "delete", "--id", "1"]);
        var after = await CommandAppContextFactory.CreateWithMemoryDb(db).RunAsync(["snapshot", "today", "-c", "2"]);

        // assert
        Assert.Contains("Test.Package.2", first.Output);
        Assert.Contains("777", first.Output);
        Assert.Contains("Test.Package.2", second.Output);
        Assert.Contains("777", second.Output);
        Assert.AreEqual(Globals.S_OK, deleted.ExitCode);
        Assert.Contains("777", after.Output);
        Assert.AreEqual(2, db.TrackedPackages.Count());
    }

    private static AppDbContext CreateDatabase()
    {
        var pkg2 = TestPackage.Create("Test.Package.2", 1, 2);
        return InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Default").GetValue(),
                CollectionEntity.Create("Blazor").GetValue(),
            ],
            [
                TestPackage.Create("Test.Package.1", 1),
                pkg2,
            ],
            [
                PackageSnapshotEntity.Create(777, pkg2),
            ]);
    }
}
