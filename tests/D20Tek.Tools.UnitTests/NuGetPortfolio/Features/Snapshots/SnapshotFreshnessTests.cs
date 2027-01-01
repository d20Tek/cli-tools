using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using System.Globalization;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Snapshots;

[TestClass]
public class SnapshotFreshnessTests
{
    [TestMethod]
    public async Task SnapshotAdd_WithFreshData_ShowsDataTimeAndRecordsIt()
    {
        // arrange
        var updated = DateTimeOffset.Now.AddHours(-2);
        var db = CreateDatabase(yesterday: 5);
        var context = CreateContext(db, updated);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains($"nuget.org download counts as of {Format(updated.LocalDateTime)}.", result.Output);
        Assert.DoesNotContain("Warning:", result.Output);
        var run = db.SnapshotRuns.Single();
        Assert.AreEqual(updated.LocalDateTime, run.DataAsOf);
        Assert.IsFalse(run.IsStale);
    }

    [TestMethod]
    public async Task SnapshotAdd_WithOldData_WarnsAndRecordsStaleRun()
    {
        // arrange
        var updated = DateTimeOffset.Now.AddHours(-36);
        var db = CreateDatabase(yesterday: 5);
        var context = CreateContext(db, updated);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains(
            $"Warning: nuget.org hasn't updated its download counts since {Format(updated.LocalDateTime)}",
            result.Output);
        Assert.Contains("Success:", result.Output);
        Assert.IsTrue(db.SnapshotRuns.Single().IsStale);
    }

    [TestMethod]
    public async Task SnapshotAdd_WithoutDataTimeAndNoChange_WarnsAndRecordsStaleRun()
    {
        // arrange
        var db = CreateDatabase(yesterday: 10);
        var context = CreateContext(db, updated: null);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains("Warning: No package changed since the last snapshot.", result.Output);
        var run = db.SnapshotRuns.Single();
        Assert.IsNull(run.DataAsOf);
        Assert.IsTrue(run.IsStale);
    }

    [TestMethod]
    public async Task SnapshotAdd_WithoutDataTimeAndChanges_ShowsNoFreshnessLine()
    {
        // arrange
        var db = CreateDatabase(yesterday: 5);
        var context = CreateContext(db, updated: null);

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.DoesNotContain("nuget.org", result.Output);
        Assert.DoesNotContain("Warning:", result.Output);
        Assert.IsFalse(db.SnapshotRuns.Single().IsStale);
    }

    [TestMethod]
    public async Task SnapshotAdd_WithQuietAndOldData_PrintsNothingButRecordsStaleRun()
    {
        // arrange
        var db = CreateDatabase(yesterday: 5);
        var context = CreateContext(db, DateTimeOffset.Now.AddDays(-2));

        // act
        var result = await context.RunAsync(["snapshot", "add", "--all", "--quiet"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(string.Empty, result.Output);
        Assert.IsTrue(db.SnapshotRuns.Single().IsStale);
    }

    [TestMethod]
    public async Task GetCurrentForAll_WithOldData_Warns()
    {
        // arrange
        var updated = DateTimeOffset.Now.AddHours(-36);
        var context = CreateContext(CreateDatabase(yesterday: 5), updated);

        // act
        var result = await context.RunAsync(["get-current", "for-all"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.Contains(
            $"Warning: nuget.org hasn't updated its download counts since {Format(updated.LocalDateTime)}",
            result.Output);
    }

    private static string Format(DateTime time) => time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static AppDbContext CreateDatabase(long yesterday)
    {
        var package = TestPackage.Create("Test.Package.1", 1);
        return InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [package],
            [PackageSnapshotEntity.Create(yesterday, package, DateOnly.FromDateTime(DateTime.Today).AddDays(-1))]);
    }

    private static CommandAppTestContext CreateContext(AppDbContext db, DateTimeOffset? updated)
    {
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Console.Profile.Width = 120;
        context.Registrar.RegisterInstance(
            typeof(INuGetSearchClient),
            new MappedNuGetSearchClient(new() { ["Test.Package.1"] = 10 }) { DownloadsUpdated = updated });
        return context;
    }
}
