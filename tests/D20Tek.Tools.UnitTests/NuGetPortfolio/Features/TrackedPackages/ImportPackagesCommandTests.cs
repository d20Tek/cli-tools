using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.TrackedPackages;

[TestClass]
public class ImportPackagesCommandTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithNewPackages_TracksAllWithOwnerSpelledAsOnNuGet()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["package", "import", "--owner", "darthpedro"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success: 3 tracked, 0 owner set, 0 already tracked.", result.Output);
        Assert.AreEqual(3, db.TrackedPackages.Count());
        Assert.IsTrue(db.TrackedPackages.All(p => p.Owner == "DarthPedro"));
        Assert.AreEqual(0, db.CollectionPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_RunTwice_AddsNoPackages()
    {
        // arrange
        var db = CreateDatabase();
        await CreateContext(db).RunAsync(["package", "import", "--owner", "DarthPedro"]);

        // act
        var result = await CreateContext(db).RunAsync(["package", "imp", "-o", "DarthPedro"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Success: 0 tracked, 0 owner set, 3 already tracked.", result.Output);
        Assert.AreEqual(3, db.TrackedPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithTrackedPackages_SetsMissingOwnerAndKeepsExistingOwner()
    {
        // arrange
        var db = CreateDatabase(
            TestPackage.Create("D20Tek.Functional"),
            TrackedPackageEntity.Create("CREATE-GUID", "SomeoneElse").GetValue());
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["package", "import", "--owner", "DarthPedro"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("1 tracked, 1 owner set, 1 already tracked.", result.Output);
        Assert.Contains("owner set", result.Output);
        Assert.AreEqual(3, db.TrackedPackages.Count());
        Assert.AreEqual("DarthPedro", db.TrackedPackages.Single(p => p.PackageId == "D20Tek.Functional").Owner);
        Assert.AreEqual("SomeoneElse", db.TrackedPackages.Single(p => p.PackageId == "CREATE-GUID").Owner);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithCollection_AddsPackagesNotAlreadyInIt()
    {
        // arrange
        var db = CreateDatabase(TestPackage.Create("create-guid", 1));
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["package", "import", "--owner", "DarthPedro", "--collection-id", "1"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("2 tracked, 1 owner set, 0 already tracked, 2 added to", result.Output);
        Assert.Contains("added", result.Output);
        Assert.AreEqual(3, db.CollectionPackages.Count(c => c.CollectionId == 1));
    }

    [TestMethod]
    public async Task ExecuteAsync_WithPromptedOwner_TracksPackages()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);
        context.Console.TestInput.PushTextWithEnter("DarthPedro");

        // act
        var result = await context.RunAsync(["package", "import"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Enter the nuget.org owner:", result.Output);
        Assert.AreEqual(3, db.TrackedPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithMissingCollection_ReturnsNotFoundError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["package", "import", "--owner", "DarthPedro", "--collection-id", "404"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("CollectionEntity with id=404 was not found", result.Output);
        Assert.AreEqual(0, db.TrackedPackages.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithOwnerWithoutPackages_ReturnsNotFoundError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["package", "import", "--owner", "Nobody"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("No packages were found on nuget.org for owner 'Nobody'.", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithSearchFailure_ReturnsError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Registrar.RegisterInstance(typeof(INuGetSearchClient), new ErrorNuGetSearchClient());

        // act
        var result = await context.RunAsync(["package", "import", "--owner", "DarthPedro"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Could not get packages for owner DarthPedro.", result.Output);
        Assert.AreEqual(0, db.TrackedPackages.Count());
    }

    private static AppDbContext CreateDatabase(params TrackedPackageEntity[] packages) =>
        InMemoryDbContext.InitializeDatabase([CollectionEntity.Create("Default").GetValue()], packages);

    private static CommandAppTestContext CreateContext(AppDbContext db) =>
        CommandAppContextFactory.CreateWithMemoryDb(db).ToIdentity()
            .Iter(c => c.Registrar.RegisterInstance(
                typeof(INuGetSearchClient),
                new MappedNuGetSearchClient(
                    new() { ["D20Tek.Functional"] = 1, ["create-guid"] = 2, ["d20tek-dicenotation"] = 3 },
                    new() { ["DarthPedro"] = ["D20Tek.Functional", "create-guid", "d20tek-dicenotation"] })))
            .Get();
}
