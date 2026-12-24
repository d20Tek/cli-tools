using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Snapshots;

[TestClass]
public class TrendViewCommandTests
{
    private const string ReportDate = "2026-12-24";

    [TestMethod]
    public async Task Week_WithCollection_ShowsGainChangeAndTotals()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "week", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "+7d");
        StringAssert.Contains(result.Output, "+134");
        StringAssert.Contains(result.Output, "41%");
        StringAssert.Contains(result.Output, "Total (2 packages)");
        StringAssert.Contains(result.Output, "379");
        StringAssert.Contains(result.Output, "1 left out of the total gain");
        StringAssert.Contains(result.Output, "week trends for 2 tracked");
        Assert.DoesNotContain("Other.Package", result.Output);
        Assert.IsLessThan(
            result.Output.IndexOf("New.Package", StringComparison.Ordinal),
            result.Output.IndexOf("Test.Package.1", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Week_WithAll_ShowsPackagesInAnyOrNoCollection()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "week", "--all", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "all packages");
        StringAssert.Contains(result.Output, "Other.Package");
        StringAssert.Contains(result.Output, "Loose.Package");
        StringAssert.Contains(result.Output, "Total (4 packages)");
        StringAssert.Contains(result.Output, "~-5");
    }

    [TestMethod]
    public async Task Month_WithCollection_ShowsMonthGain()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "month", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "+1m");
        StringAssert.Contains(result.Output, "~+229");
        StringAssert.Contains(result.Output, "month trends for 2 tracked");
    }

    [TestMethod]
    public async Task Year_WithCollection_ShowsNoGainWithoutYearOfHistory()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "year", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "+1y");
        StringAssert.Contains(result.Output, "2 left out of the total gain");
        StringAssert.Contains(result.Output, "year trends for 2 tracked");
    }

    [TestMethod]
    public async Task Week_WithAllPackagesGaining_ShowsLegendWithoutLeftOut()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [pkg],
            [Snapshot(pkg, 17, 10), Snapshot(pkg, 24, 15)]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["snapshot", "week", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "+5");
        StringAssert.Contains(result.Output, "no earlier snapshot");
        Assert.DoesNotContain("left out", result.Output);
    }

    [TestMethod]
    public async Task Week_WithPackageWithoutSnapshots_ShowsMissingValuesLast()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [pkg, TestPackage.Create("Untracked.Yet", 1)],
            [Snapshot(pkg, 24, 15)]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["snapshot", "week", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Total (2 packages)");
        StringAssert.Contains(result.Output, "2 left out of the total gain");
        Assert.IsLessThan(
            result.Output.IndexOf("Untracked.Yet", StringComparison.Ordinal),
            result.Output.IndexOf("Test.Package.1", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Week_WithoutDate_UsesToday()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [pkg],
            [PackageSnapshotEntity.Create(42, pkg)]);
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);

        // act
        var result = await context.RunAsync(["snapshot", "week", "-c", "1"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "42");
        StringAssert.Contains(result.Output, DateOnly.FromDateTime(DateTime.Today).ToString());
    }

    [TestMethod]
    public async Task Week_WithoutScope_PromptsForCollection()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());
        context.Console.TestInput.PushTextWithEnter("1");

        // act
        var result = await context.RunAsync(["snapshot", "week", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Enter the collection id:");
        StringAssert.Contains(result.Output, "(collection 1)");
    }

    [TestMethod]
    public async Task Week_WithAllAndCollection_ReturnsConflictError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "week", "--all", "-c", "1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "Use either --collection-id or --all");
    }

    [TestMethod]
    public async Task Week_WithUnknownCollection_ReturnsNotFoundError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "week", "-c", "99"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "id=99 was not found");
    }

    [TestMethod]
    public async Task Week_WithEmptyCollection_ShowsNoPackages()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["snapshot", "week", "-c", "3", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "No tracked packages to show");
        StringAssert.Contains(result.Output, "Total (0 packages)");
        StringAssert.Contains(result.Output, "week trends for 0 tracked");
    }

    [TestMethod]
    public async Task Week_WithAlias_RunsWeekView()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());

        // act
        var result = await context.RunAsync(["s", "w", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "+134");
    }

    private static AppDbContext CreateDatabase()
    {
        var pkg1 = TestPackage.Create("Test.Package.1", 1);
        var pkg2 = TestPackage.Create("New.Package", 1);
        var other = TestPackage.Create("Other.Package", 2);
        var loose = TestPackage.Create("Loose.Package");
        return InMemoryDbContext.InitializeDatabase(
            [
                CollectionEntity.Create("Default").GetValue(),
                CollectionEntity.Create("Other").GetValue(),
                CollectionEntity.Create("Empty").GetValue(),
            ],
            [pkg1, pkg2, other, loose],
            [
                PackageSnapshotEntity.Create(100, pkg1, new DateOnly(2026, 11, 20)),
                Snapshot(pkg1, 10, 100),
                Snapshot(pkg1, 17, 195),
                Snapshot(pkg1, 24, 329),
                Snapshot(pkg2, 24, 50),
                Snapshot(other, 20, 70),
                Snapshot(other, 24, 75),
                Snapshot(loose, 16, 30),
                Snapshot(loose, 24, 25),
            ]);
    }

    private static PackageSnapshotEntity Snapshot(TrackedPackageEntity pkg, int day, long downloads) =>
        PackageSnapshotEntity.Create(downloads, pkg, new DateOnly(2026, 12, day));
}
