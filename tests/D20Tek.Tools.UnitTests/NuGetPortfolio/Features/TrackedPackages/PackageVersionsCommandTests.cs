using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.TrackedPackages;

[TestClass]
public class PackageVersionsCommandTests
{
    private const string ReportDate = "2026-12-24";

    [TestMethod]
    public async Task Versions_WithPackageId_ShowsTableSortedByWeek()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "test.package.1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Test.Package.1  4 versions  329 total");
        StringAssert.Contains(result.Output, $"Downloads by version ending {new DateOnly(2026, 12, 24)}");
        StringAssert.Contains(result.Output, "│ 2.0.0        │   130 │ +10 │ +30 │ +130 │");
        StringAssert.Contains(result.Output, "│ All versions │ 1,445 │ +15 │ +45 │ +345 │");
        AssertOrder(result.Output, "2.0.0", "1.0.0", "10.0.0-beta", "0.5.0");
        StringAssert.Contains(result.Output, "Showed 4 versions of 'Test.Package.1'.");
        Assert.DoesNotContain("Version history starts", result.Output);
        Assert.DoesNotContain("more (use --top 0", result.Output);
    }

    [TestMethod]
    [DataRow("day", new[] { "2.0.0", "1.0.0", "10.0.0-beta", "0.5.0" }, DisplayName = "Day")]
    [DataRow("month", new[] { "1.0.0", "2.0.0", "10.0.0-beta", "0.5.0" }, DisplayName = "Month")]
    [DataRow("total", new[] { "0.5.0", "1.0.0", "2.0.0", "10.0.0-beta" }, DisplayName = "Total")]
    [DataRow("version", new[] { "10.0.0-beta", "2.0.0", "1.0.0", "0.5.0" }, DisplayName = "Version")]
    public async Task Versions_WithSort_OrdersRows(string sort, string[] expected)
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["p", "v", "-i", "1", "-s", sort, "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        AssertOrder(result.Output, expected);
    }

    [TestMethod]
    public async Task Versions_WithTop_ShowsFewerRowsButTotalsAll()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["p", "v", "-p", "Test.Package.1", "-t", "2", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "│ 1.0.0 ");
        Assert.DoesNotContain("│ 0.5.0 ", result.Output);
        StringAssert.Contains(result.Output, "1,445");
        StringAssert.Contains(result.Output, "and 2 more (use --top 0 to show all)");
    }

    [TestMethod]
    public async Task Versions_WithoutTop_ShowsTwentyRows()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "Many.Versions", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Many.Versions  21 versions  210 total");
        StringAssert.Contains(result.Output, "│ 1.0.20 ");
        StringAssert.Contains(result.Output, "│ 1.0.1 ");
        Assert.DoesNotContain("│ 1.0.0 ", result.Output);
        StringAssert.Contains(result.Output, "and 1 more (use --top 0 to show all)");
    }

    [TestMethod]
    public async Task Versions_WithTopZero_ShowsAllRows()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["p", "v", "-p", "Test.Package.1", "-t", "0", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        AssertOrder(result.Output, "2.0.0", "1.0.0", "10.0.0-beta", "0.5.0");
        Assert.DoesNotContain("more (use --top 0", result.Output);
    }

    [TestMethod]
    public async Task Versions_WithHistoryInsideWindow_NotesStartAndMarksGains()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "New.History", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "New.History  1 version  15 total");
        StringAssert.Contains(result.Output, $"Version history starts {new DateOnly(2026, 12, 23)}");
        StringAssert.Contains(result.Output, "│ 3.0.0        │    15 │  +5 │ ~+5 │  ~+5 │");
        StringAssert.Contains(result.Output, "│ All versions │    15 │  +5 │ ~+5 │  ~+5 │");
    }

    [TestMethod]
    [DataRow("day")]
    [DataRow("week")]
    [DataRow("month")]
    public async Task Versions_WithHistoryOnlyOnLatestDay_ShowsMissingGains(string sort)
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "Today.Only", "-s", sort, "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "│ 1.0.0        │     8 │   - │   - │    - │");
        StringAssert.Contains(result.Output, "│ All versions │     8 │   - │   - │    - │");
        Assert.DoesNotContain("Version history starts", result.Output);
    }

    [TestMethod]
    public async Task Versions_WithStaleSnapshot_EndsOnLatestSnapshot()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "Stale.Package", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, $"Downloads by version ending {new DateOnly(2026, 12, 20)}");
        StringAssert.Contains(result.Output, "+4");
    }

    [TestMethod]
    public async Task Versions_WithBarePackage_SaysNoHistory()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "Bare.Package"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Bare.Package  0 versions  - total");
        StringAssert.Contains(result.Output, "No version history yet.");
        StringAssert.Contains(result.Output, "Showed 0 versions of 'Bare.Package'.");
    }

    [TestMethod]
    public async Task Versions_WithoutPackage_PromptsForPackageId()
    {
        // arrange
        var context = CreateContext();
        context.Console.TestInput.PushTextWithEnter("Test.Package.1");

        // act
        var result = await context.RunAsync(["package", "versions", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Enter the NuGet package id:");
        StringAssert.Contains(result.Output, "Showed 4 versions of 'Test.Package.1'.");
    }

    [TestMethod]
    [DataRow("-t", "-1", "--top must be 0 or more.", DisplayName = "Negative top")]
    [DataRow("-i", "1", "Use either --package-id or --id, not both.", DisplayName = "Both ids")]
    public async Task Versions_WithInvalidOptions_ReturnsError(string option, string value, string message)
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "Test.Package.1", option, value]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, message);
    }

    [TestMethod]
    public async Task Versions_WithUntrackedPackageId_ReturnsNotTrackedError()
    {
        // arrange
        var context = CreateContext();

        // act
        var result = await context.RunAsync(["package", "versions", "-p", "Nope"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "'Nope' is not tracked");
    }

    [ExcludeFromCodeCoverage]
    private static void AssertOrder(string output, params string[] versions)
    {
        var positions = versions.Select(v => output.IndexOf($"│ {v} ", StringComparison.Ordinal)).ToArray();
        Assert.IsTrue(positions.All(p => p >= 0), $"Missing a version row in:\n{output}");
        CollectionAssert.AreEqual(positions.Order().ToArray(), positions);
    }

    private static CommandAppTestContext CreateContext()
    {
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());
        context.Console.Profile.Width = 120;
        return context;
    }

    private static AppDbContext CreateDatabase()
    {
        var pkg = TestPackage.Create("Test.Package.1", 1);
        var newHistory = TestPackage.Create("New.History");
        var todayOnly = TestPackage.Create("Today.Only");
        var stale = TestPackage.Create("Stale.Package");
        var bare = TestPackage.Create("Bare.Package");
        var many = TestPackage.Create("Many.Versions");
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue()],
            [pkg, newHistory, todayOnly, stale, bare, many],
            [
                Snapshot(pkg, 10, 100), Snapshot(pkg, 24, 329),
                Snapshot(newHistory, 23, 10), Snapshot(newHistory, 24, 15),
                Snapshot(todayOnly, 24, 8),
                Snapshot(stale, 20, 50),
                Snapshot(many, 24, 210),
            ]);

        db.PackageVersionSnapshots.AddRange(Enumerable.Range(0, 21).SelectMany(i => new[]
        {
            Version(many, $"1.0.{i}", Day(1), 0), Version(many, $"1.0.{i}", Day(24), i)
        }));

        db.PackageVersionSnapshots.AddRange(
            Version(pkg, "1.0.0", new(2026, 11, 1), 100), Version(pkg, "1.0.0", new(2026, 11, 30), 300),
            Version(pkg, "1.0.0", Day(20), 305), Version(pkg, "1.0.0", Day(24), 310),
            Version(pkg, "2.0.0", Day(10), 100), Version(pkg, "2.0.0", Day(23), 120),
            Version(pkg, "2.0.0", Day(24), 130),
            Version(pkg, "10.0.0-beta", Day(23), 5),
            Version(pkg, "0.5.0", new(2026, 11, 1), 1000),
            Version(newHistory, "3.0.0", Day(23), 10), Version(newHistory, "3.0.0", Day(24), 15),
            Version(todayOnly, "1.0.0", Day(24), 8),
            Version(stale, "1.0.0", Day(19), 46), Version(stale, "1.0.0", Day(20), 50),
            Version(stale, "1.0.0", Day(24), 99));
        db.SaveChanges();
        return db;
    }

    private static DateOnly Day(int day) => new(2026, 12, day);

    private static PackageSnapshotEntity Snapshot(TrackedPackageEntity pkg, int day, long downloads) =>
        PackageSnapshotEntity.Create(downloads, pkg, Day(day));

    private static PackageVersionSnapshotEntity Version(
        TrackedPackageEntity pkg,
        string version,
        DateOnly date,
        long count) =>
        PackageVersionSnapshotEntity.Create(pkg, version, date, count);
}
