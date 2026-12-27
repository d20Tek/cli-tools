using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Dashboard;

[TestClass]
public class DashboardCommandTests
{
    private const string ReportDate = "2026-12-24";

    [TestMethod]
    public async Task Dashboard_WithAllPackages_ShowsSummaryTableAndGainers()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dashboard", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "4 packages");
        StringAssert.Contains(result.Output, "1,775 downloads");
        StringAssert.Contains(result.Output, "~+65 today");
        StringAssert.Contains(result.Output, "~+150 this week");
        StringAssert.Contains(result.Output, "(1 left out)");
        StringAssert.Contains(result.Output, "(all packages)");
        StringAssert.Contains(result.Output, "vs prev");
        StringAssert.Contains(result.Output, "▲ 100%");
        StringAssert.Contains(result.Output, "8 weeks");
        StringAssert.Contains(result.Output, "Top gainers this week");
        StringAssert.Contains(result.Output, "█");
        StringAssert.Contains(result.Output, "Dashboard shows 4 tracked packages.");
        Assert.DoesNotContain("more (use --top 0", result.Output);
        AssertInOrder(result.Output, "Alpha", "Gamma", "Beta", "Delta");
    }

    [TestMethod]
    [DataRow("total", "Beta", "Gamma", "Alpha", "Delta")]
    [DataRow("day", "Gamma", "Alpha", "Beta", "Delta")]
    [DataRow("change", "Beta", "Gamma", "Alpha", "Delta")]
    [DataRow("week", "Alpha", "Gamma", "Beta", "Delta")]
    public async Task Dashboard_WithSort_OrdersPackagesLargestFirst(
        string sort,
        string first,
        string second,
        string third,
        string fourth)
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--sort", sort, "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        AssertInOrder(result.Output, first, second, third, fourth);
    }

    [TestMethod]
    public async Task Dashboard_WithNameSort_OrdersPackagesAlphabetically()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--sort", "name", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        AssertInOrder(result.Output, "Alpha", "Beta", "Delta", "Gamma");
    }

    [TestMethod]
    public async Task Dashboard_WithNameSort_IgnoresCaseAndMissingSnapshots()
    {
        // arrange
        var pkg = TestPackage.Create("charlie");
        var db = InMemoryDbContext.InitializeDatabase(
            [],
            [TestPackage.Create("Bravo"), pkg, TestPackage.Create("alpha")],
            [Snapshot(pkg, 24, 5)]);
        var context = CreateContext(db, width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--sort", "name", "--top", "2", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        AssertInOrder(result.Output, "alpha", "Bravo");
        Assert.DoesNotContain("│ charlie", result.Output);
        StringAssert.Contains(result.Output, "and 1 more");
    }

    [TestMethod]
    public async Task Dashboard_WithTop_ListsOnlyTopPackagesAndCountsTheRest()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--top", "2", "--sort", "total", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "and 2 more (use --top 0 to show all)");
        StringAssert.Contains(result.Output, "4 packages");
        Assert.DoesNotContain("Delta", result.Output);
    }

    [TestMethod]
    public async Task Dashboard_WithTopZero_ListsAllPackages()
    {
        // arrange
        var db = InMemoryDbContext.InitializeDatabase([], CreatePackages(20, out var snapshots), snapshots);
        var context = CreateContext(db, width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--top", "0", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Package.20");
        Assert.DoesNotContain("more (use --top 0", result.Output);
    }

    [TestMethod]
    public async Task Dashboard_WithDefaultTop_ListsFifteenPackages()
    {
        // arrange
        var db = InMemoryDbContext.InitializeDatabase([], CreatePackages(20, out var snapshots), snapshots);
        var context = CreateContext(db, width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "and 5 more");
    }

    [TestMethod]
    public async Task Dashboard_WithCollection_ShowsOnlyCollectionPackages()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "-c", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "3 packages");
        StringAssert.Contains(result.Output, "1,235 downloads");
        StringAssert.Contains(result.Output, "(collection 1)");
        Assert.DoesNotContain("Gamma", result.Output);
    }

    [TestMethod]
    public async Task Dashboard_WithNarrowConsole_DropsChangeColumn()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 60, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "+1d");
        StringAssert.Contains(result.Output, "8 weeks");
        Assert.DoesNotContain("vs prev", result.Output);
    }

    [TestMethod]
    public async Task Dashboard_WithoutUnicode_UsesAsciiArrowsAndBars()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: false);

        // act
        var result = await context.RunAsync(["dash", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "^ 100%");
        StringAssert.Contains(result.Output, new string('#', 30));
        Assert.DoesNotContain(new string('#', 31), result.Output);
        Assert.DoesNotContain("█", result.Output);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dashboard_WithLongPackageId_ShortensGainerLabel(bool unicode)
    {
        // arrange
        var pkg = TestPackage.Create("D20Tek.Spectre.Console.Extensions.Configuration");
        var db = InMemoryDbContext.InitializeDatabase([], [pkg], [Snapshot(pkg, 17, 1), Snapshot(pkg, 24, 9)]);
        var context = CreateContext(db, width: 120, unicode);

        // act
        var result = await context.RunAsync(["dash", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "D20Tek.Spectre.Console.Extens...");
    }

    [TestMethod]
    public async Task Dashboard_WithNoGains_ShowsMissingGainsAndNoChart()
    {
        // arrange
        var pkg = TestPackage.Create("Delta");
        var db = InMemoryDbContext.InitializeDatabase([], [pkg], [Snapshot(pkg, 24, 5)]);
        var context = CreateContext(db, width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "- today  - this week");
        Assert.DoesNotContain("Top gainers", result.Output);
    }

    [TestMethod]
    [DataRow("total")]
    [DataRow("week")]
    public async Task Dashboard_WithPackageWithoutSnapshots_ListsItLast(string sort)
    {
        // arrange
        var pkg = TestPackage.Create("Delta");
        var db = InMemoryDbContext.InitializeDatabase([], [TestPackage.Create("Alpha"), pkg], [Snapshot(pkg, 24, 5)]);
        var context = CreateContext(db, width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--sort", sort, "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "2 packages  5 downloads");
        AssertInOrder(result.Output, "Delta", "Alpha");
    }

    [TestMethod]
    public async Task Dashboard_WithoutDate_UsesToday()
    {
        // arrange
        var pkg = TestPackage.Create("Delta");
        var db = InMemoryDbContext.InitializeDatabase([], [pkg], [PackageSnapshotEntity.Create(42, pkg)]);
        var context = CreateContext(db, width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "42 downloads");
        StringAssert.Contains(result.Output, DateOnly.FromDateTime(DateTime.Today).ToString());
    }

    [TestMethod]
    public async Task Dashboard_WithNoTrackedPackages_ShowsImportHint()
    {
        // arrange
        var context = CreateContext(InMemoryDbContext.Create(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "No tracked packages yet");
        StringAssert.Contains(result.Output, "package import --owner");
        StringAssert.Contains(result.Output, "Dashboard shows 0 tracked packages.");
    }

    [TestMethod]
    public async Task Dashboard_WithUnknownCollection_ReturnsNotFoundError()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "-c", "99"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "id=99 was not found");
    }

    [TestMethod]
    public async Task Dashboard_WithNegativeTop_ReturnsValidationError()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--top", "-1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "--top must be 0 or more.");
    }

    [TestMethod]
    public async Task Dashboard_WithUnknownSort_ReturnsError()
    {
        // arrange
        var context = CreateContext(CreateDatabase(), width: 120, unicode: true);

        // act
        var result = await context.RunAsync(["dash", "--sort", "bogus"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "bogus");
    }

    private static CommandAppTestContext CreateContext(AppDbContext db, int width, bool unicode)
    {
        var context = CommandAppContextFactory.CreateWithMemoryDb(db);
        context.Console.Profile.Width = width;
        context.Console.Profile.Capabilities.Unicode = unicode;
        return context;
    }

    private static AppDbContext CreateDatabase()
    {
        var alpha = TestPackage.Create("Alpha", 1);
        var beta = TestPackage.Create("Beta", 1);
        var gamma = TestPackage.Create("Gamma");
        var delta = TestPackage.Create("Delta", 1);
        return InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [alpha, beta, gamma, delta],
            [
                Snapshot(alpha, 16, 100), Snapshot(alpha, 17, 110), Snapshot(alpha, 23, 180), Snapshot(alpha, 24, 200),
                Snapshot(beta, 10, 1_000), Snapshot(beta, 17, 1_010),
                Snapshot(beta, 23, 1_025), Snapshot(beta, 24, 1_030),
                Snapshot(gamma, 15, 500), Snapshot(gamma, 24, 540),
                Snapshot(delta, 24, 5),
            ]);
    }

    private static TrackedPackageEntity[] CreatePackages(int count, out PackageSnapshotEntity[] snapshots)
    {
        var packages = Enumerable.Range(1, count).Select(i => TestPackage.Create($"Package.{i}")).ToArray();
        snapshots = [.. packages.Select((p, i) => Snapshot(p, 24, i))];
        return packages;
    }

    private static PackageSnapshotEntity Snapshot(TrackedPackageEntity pkg, int day, long downloads) =>
        PackageSnapshotEntity.Create(downloads, pkg, new DateOnly(2026, 12, day));

    private static void AssertInOrder(string output, params string[] values)
    {
        var positions = values.Select(v => output.IndexOf(v, StringComparison.Ordinal)).ToArray();
        CollectionAssert.AreEqual(positions.Order().ToArray(), positions, string.Join(", ", values));
        Assert.IsFalse(positions.Contains(-1));
    }
}
