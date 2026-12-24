using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.TrackedPackages;

[TestClass]
public class EditTrackedPackageCommandTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithValidProperties_UpdatesCollectionEntity()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabaseWithPackages());

        // act
        var result = await context.RunAsync(
            ["package", "edit", "--id", "2", "--package-id", "Test.Package.2.Updated"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("'Test.Package.2.Updated'", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithMissingId_ReturnsNotFoundError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb();

        // act
        var result = await context.RunAsync(
            ["package", "edit", "--id", "999", "--package-id", "Test.Package.2.Updated"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("not found", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithEmptyProperties_UpdatesPackageEntity()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabaseWithPackages());
        context.Console.TestInput.PushTextWithEnter("2");
        context.Console.TestInput.PushTextWithEnter("Test.Package.2.Interactive");

        // act
        var result = await context.RunAsync(["package", "edit"]);

        // assert
        Assert.IsNotNull(result);
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success:", result.Output);
        Assert.Contains("'Test.Package.2.Interactive'", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithPackageIdTrackedByOtherPackage_ReturnsConflictError()
    {
        // arrange
        var db = CreateDatabaseWithPackages();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "edit", "--id", "2", "--package-id", "TEST.PACKAGE.1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error:", result.Output);
        Assert.Contains("'TEST.PACKAGE.1' is already tracked", result.Output);
        Assert.AreEqual("Test.Package.2", db.TrackedPackages.AsNoTracking().Single(p => p.Id == 2).PackageId);
    }

    [TestMethod]
    public async Task ExecuteAsync_ChangingCaseOfOwnPackageId_UpdatesPackageEntity()
    {
        // arrange
        var db = CreateDatabaseWithPackages();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["package", "edit", "--id", "2", "--package-id", "TEST.Package.2"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Updated tracked package: 'TEST.Package.2' [Id: 2]", result.Output);
        Assert.AreEqual("TEST.Package.2", db.TrackedPackages.AsNoTracking().Single(p => p.Id == 2).PackageId);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithOwner_UpdatesOwnerOnlyWhenGiven()
    {
        // arrange
        var db = CreateDatabaseWithPackages();

        // act
        var withOwner = await CommandAppContextFactory.CreateWithMemoryDb(db)
            .RunAsync(["package", "edit", "-i", "2", "-p", "Test.Package.2", "-o", "DarthPedro"]);
        var withoutOwner = await CommandAppContextFactory.CreateWithMemoryDb(db)
            .RunAsync(["package", "edit", "-i", "2", "-p", "Test.Package.2.Renamed"]);

        // assert
        Assert.AreEqual(Globals.S_OK, withOwner.ExitCode);
        Assert.AreEqual(Globals.S_OK, withoutOwner.ExitCode);
        var package = db.TrackedPackages.AsNoTracking().Single(p => p.Id == 2);
        Assert.AreEqual("Test.Package.2.Renamed", package.PackageId);
        Assert.AreEqual("DarthPedro", package.Owner);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithTooLongOwner_ReturnsValidationError()
    {
        // arrange
        var db = CreateDatabaseWithPackages();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var tooLong = new string('x', 65);
        var result = await context.RunAsync(["package", "edit", "-i", "2", "-p", "Test.Package.2", "-o", tooLong]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("owner must be 64 characters or less", result.Output);
    }

    private AppDbContext CreateDatabaseWithPackages() =>
        InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Default").GetValue(),
                CollectionEntity.Create("OtherCollection").GetValue(),
            ],
            [
                TestPackage.Create("Test.Package.1", 1),
                TestPackage.Create("Test.Package.2", 1),
                TestPackage.Create("Test.Package.3", 1)
            ]);
}
