using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.TrackedPackages;

[TestClass]
public class AddTrackedPackageCommandTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithValidPackageProperties_CreatesTrackedPackageEntity()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabaseWithCollections());

        // act
        var result = await context.RunAsync(
            ["package", "add", "--package-id", "test-package-1", "--collection-id", "1"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("Created a new tracked package: 'test-package-1' [Id: 1] in collection", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyProperties_CreatesTrackedPackageWithoutCollection()
    {
        // arrange
        var db = CreateDatabaseWithCollections();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Console.TestInput.PushTextWithEnter("interactive-package-id");

        // act
        var result = await context.RunAsync(["package", "add"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Created a new tracked package: 'interactive-package-id' [Id: 1].", result.Output);
        Assert.AreEqual(1, db.TrackedPackages.Count());
        Assert.AreEqual(0, db.CollectionPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithTrackedPackageAndNewCollection_AddsPackageToCollection()
    {
        // arrange
        var db = CreateDatabaseWithPackage();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "add", "-p", "TEST.PACKAGE.1", "--collection-id", "2"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Added 'Test.Package.1' [Id: 1] to collection 'Blazor'.", result.Output);
        Assert.AreEqual(1, db.TrackedPackages.Count());
        CollectionAssert.AreEquivalent(new[] { 1, 2 }, db.CollectionPackages.Select(c => c.CollectionId).ToArray());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithTrackedPackageAndNoCollection_ReturnsConflictError()
    {
        // arrange
        var db = CreateDatabaseWithPackage();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "add", "--package-id", "test.package.1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("The package 'Test.Package.1' is already tracked.", result.Output);
        Assert.AreEqual(1, db.TrackedPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithTrackedPackageAlreadyInCollection_ReturnsConflictError()
    {
        // arrange
        var db = CreateDatabaseWithPackage();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "add", "-p", "Test.Package.1", "--collection-id", "1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("'Test.Package.1' is already in the collection with id=1", result.Output);
        Assert.AreEqual(1, db.CollectionPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithLongCollectionName_ReturnsValidationError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabaseWithCollections());
        context.Console.TestInput.PushTextWithEnter(
            "Super long text that goes over max length: a;sdlkjf alkjfad ;ajf;lka sdfaj;lkjfa;lkdjf a;jf a;lkdsjf a;lkj fal;kdjf a;lkjf a;a;sdlkjf alkjfad ;ajf;lka sdfaj;lkjfa;lkdjf a;jf a;lkdsjf a;lkj fal;kdjf a;lkjf a;a;sdlkjf alkjfad ;ajf;lka sdfaj;lkjfa;lkdjf a;jf a;lkdsjf a;lkj fal;kdjf a;lkjf a;");

        // act
        var result = await context.RunAsync(["package", "add", "--collection-id", "1"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("256 characters or less", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithMissingCollectionId_ReturnsNotFoundError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb();

        // act
        var result = await context.RunAsync(
            ["package", "add", "--package-id", "test-package-2", "--collection-id", "404"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("not found", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithOwner_CreatesTrackedPackageWithOwner()
    {
        // arrange
        var db = CreateDatabaseWithCollections();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "add", "-p", "test-package-1", "-o", "DarthPedro"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual("DarthPedro", db.TrackedPackages.Single().Owner);
    }

    private AppDbContext CreateDatabaseWithCollections() =>
        InMemoryDbContext.InitializeDatabase(
        [
            CollectionEntity.Create("Default").GetValue(),
        ]);

    private AppDbContext CreateDatabaseWithPackage() =>
        InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Default").GetValue(),
                CollectionEntity.Create("Blazor").GetValue(),
            ],
            [
                TestPackage.Create("Test.Package.1", 1),
            ]);
}
