using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Snapshots;

[TestClass]
public class AddSnapshotAllQuietTests
{
    [TestMethod]
    public async Task ExecuteAsync_WithAll_SnapshotsEveryPackageIncludingOnesOutsideCollections()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Snapshot downloads saved for 2 tracked packages", result.Output);
        Assert.Contains("(3 version counts", result.Output);
        Assert.AreEqual(2, db.PackageSnapshots.Count());
        Assert.AreEqual(3, db.PackageVersionSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithAllTwiceOnSameDay_KeepsOneRowPerPackageAndVersion()
    {
        // arrange
        var db = CreateDatabase();
        await CreateContext(db).RunAsync(["snapshot", "add", "-a"]);

        // act
        var result = await CreateContext(db).RunAsync(["snapshot", "add", "-a"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("(0 version counts", result.Output);
        Assert.AreEqual(2, db.PackageSnapshots.Count());
        Assert.AreEqual(3, db.PackageVersionSnapshots.Count());
        Assert.AreEqual(2, db.SnapshotRuns.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithAllAndQuiet_PrintsNothingOnSuccess()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all", "--quiet"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Output);
        Assert.AreEqual(2, db.PackageSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithQuietAndOneFailedLookup_PrintsOnlyErrorAndWarning()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Registrar.RegisterInstance(
            typeof(INuGetSearchClient),
            new MappedNuGetSearchClient(new() { ["Test.Package.1"] = 10 }));

        // act
        var result = await context.RunAsync(["snapshot", "add", "-a", "-q"]);

        // assert
        Assert.AreEqual(Globals.S_PARTIAL, result.ExitCode);
        Assert.Contains("Error: Package with id=Test.Package.2 not found.", result.Output);
        Assert.Contains("Warning:", result.Output);
        Assert.DoesNotContain("Test.Package.1", result.Output);
        Assert.AreEqual(1, db.PackageSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithQuietAndAllLookupsFailed_ReturnsFailure()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Registrar.RegisterInstance(typeof(INuGetSearchClient), new ErrorNuGetSearchClient());

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all", "--quiet"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Error: Package with id=Test.Package.1 not found.", result.Output);
        Assert.AreEqual(0, db.PackageSnapshots.Count());
    }

    [TestMethod]
    public async Task ExecuteAsync_WithAllAndCollectionId_ReturnsConflictError()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all", "--collection-id", "1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("Use either --collection-id or --all, not both.", result.Output);
        Assert.AreEqual(0, db.PackageSnapshots.Count());
        Assert.AreEqual("invalid options", db.SnapshotRuns.Single().Scope);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithQuietAndNoScope_ReturnsErrorWithoutPrompting()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--quiet"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        Assert.Contains("--quiet needs --collection-id or --all", result.Output);
        Assert.DoesNotContain("Enter the collection id:", result.Output);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithNoScope_PromptsForCollection()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);
        context.Console.TestInput.PushTextWithEnter("1");

        // act
        var result = await context.RunAsync(["snapshot", "add"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Enter the collection id:", result.Output);
        Assert.AreEqual(1, db.PackageSnapshots.Count());
        Assert.AreEqual("collection 1", db.SnapshotRuns.Single().Scope);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithPartialFailure_RecordsRunCounts()
    {
        // arrange
        var db = CreateDatabase();
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Registrar.RegisterInstance(
            typeof(INuGetSearchClient),
            new MappedNuGetSearchClient(
                new() { ["Test.Package.1"] = 10 },
                versions: new() { ["Test.Package.1"] = [new("1.0.0", 4), new("1.1.0", 6)] }));
        var before = DateTime.Now;

        // act
        await context.RunAsync(["snapshot", "add", "--all", "--quiet"]);

        // assert
        var run = db.SnapshotRuns.Single();
        Assert.AreEqual("all", run.Scope);
        Assert.AreEqual(1, run.Saved);
        Assert.AreEqual(1, run.Failed);
        Assert.AreEqual(2, run.VersionsChanged);
        Assert.AreEqual("Package with id=Test.Package.2 not found.", run.Errors);
        Assert.IsGreaterThanOrEqualTo(before, run.StartedAt);
    }

    [TestMethod]
    public async Task ExecuteAsync_WithMissingCollection_RecordsFailedRun()
    {
        // arrange
        var db = CreateDatabase();
        var context = CreateContext(db);

        // act
        var result = await context.RunAsync(["snapshot", "add", "-c", "404", "-q"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        var run = db.SnapshotRuns.Single();
        Assert.AreEqual("collection 404", run.Scope);
        Assert.AreEqual(0, run.Saved);
        Assert.AreEqual(0, run.Failed);
        Assert.Contains("CollectionEntity with id=404 was not found", run.Errors!);
    }

    private static AppDbContext CreateDatabase() =>
        InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [
                TestPackage.Create("Test.Package.1", 1),
                TestPackage.Create("Test.Package.2"),
            ]);

    private static CommandAppTestContext CreateContext(AppDbContext db) =>
        CommandAppContextFactory.CreateWithMemoryDb(db).ToIdentity()
            .Iter(c => c.Registrar.RegisterInstance(
                typeof(INuGetSearchClient),
                new MappedNuGetSearchClient(
                    new() { ["Test.Package.1"] = 10, ["Test.Package.2"] = 20 },
                    versions: new()
                    {
                        ["Test.Package.1"] = [new("1.0.0", 4), new("1.1.0", 6)],
                        ["Test.Package.2"] = [new("2.0.0", 20)],
                    })))
            .Get();
}
