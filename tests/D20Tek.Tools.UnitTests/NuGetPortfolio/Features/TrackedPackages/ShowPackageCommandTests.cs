using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.TrackedPackages;

[TestClass]
public class ShowPackageCommandTests
{
    private const string ReportDate = "2026-12-24";
    private static readonly DateOnly _reportDate = new(2026, 12, 24);

    [TestMethod]
    public async Task Show_WithPackageId_ShowsSummaryDailyGainsAndVersions()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "test.package.1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Test.Package.1  329 total  +29 today  +134 this week  ▲ 41%");
        StringAssert.Contains(result.Output, "Owner: DarthPedro");
        StringAssert.Contains(result.Output, "Collections: Blazor, Default");
        StringAssert.Contains(result.Output, "Tracked since:");
        StringAssert.Contains(result.Output, "Daily gains, last 14 days");
        StringAssert.Contains(result.Output, _reportDate.AddDays(-13).ToString("M/d"));
        StringAssert.Contains(result.Output, "Downloads by version, last 7 days");
        StringAssert.Contains(result.Output, "2.0.0");
        StringAssert.Contains(result.Output, "130");
        StringAssert.Contains(result.Output, "Showed details for 'Test.Package.1'.");
        Assert.DoesNotContain("Version history starts", result.Output);
    }

    [TestMethod]
    public async Task Show_WithNumericId_ShowsPackage()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-i", "1", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Showed details for 'Test.Package.1'.");
    }

    [TestMethod]
    public async Task Show_WithoutPackage_PromptsForPackageId()
    {
        // arrange
        var context = CreateContext(unicode: true);
        context.Console.TestInput.PushTextWithEnter("Test.Package.1");

        // act
        var result = await context.RunAsync(["package", "show", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Enter the NuGet package id:");
        StringAssert.Contains(result.Output, "Showed details for 'Test.Package.1'.");
    }

    [TestMethod]
    public async Task Show_WithBarePackage_ShowsMissingValues()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "Bare.Package", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Bare.Package  - total  - today  - this week  -");
        StringAssert.Contains(result.Output, "Owner: -");
        StringAssert.Contains(result.Output, "Collections: none");
        StringAssert.Contains(result.Output, "No version history yet.");
    }

    [TestMethod]
    public async Task Show_WithVersionHistoryInsideWindow_NotesHistoryStart()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "New.History", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, $"Version history starts {new DateOnly(2026, 12, 23)}");
        StringAssert.Contains(result.Output, "3.0.0");
    }

    [TestMethod]
    public async Task Show_WithNoVersionGains_SaysSo()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "Quiet.Package", "-d", ReportDate]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "No version downloads in this period.");
    }

    [TestMethod]
    public async Task Show_WithDaysAndNoUnicode_DrawsAsciiCharts()
    {
        // arrange
        var context = CreateContext(unicode: false);
        string[] args = ["package", "show", "-p", "Test.Package.1", "--days", "40", "-d", ReportDate];

        // act
        var result = await context.RunAsync(args);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Daily gains, last 40 days");
        StringAssert.Contains(result.Output, "0 +");
        StringAssert.Contains(result.Output, "^ 41%");
        StringAssert.Contains(result.Output, new string('#', 30));
        Assert.DoesNotContain("█", result.Output);
    }

    [TestMethod]
    public async Task Show_WithAliasAndNoDate_UsesToday()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["p", "s", "-p", "Bare.Package"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, DateOnly.FromDateTime(DateTime.Today).ToString("M/d"));
    }

    [TestMethod]
    public async Task Show_WithPackageIdAndId_ReturnsError()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "Test.Package.1", "-i", "1"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "Use either --package-id or --id, not both.");
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("61")]
    public async Task Show_WithDaysOutOfRange_ReturnsError(string days)
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "Test.Package.1", "--days", days]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "--days must be from 2 to 60.");
    }

    [TestMethod]
    public async Task Show_WithUntrackedPackageId_ReturnsNotTrackedError()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-p", "Nope"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "'Nope' is not tracked");
    }

    [TestMethod]
    public async Task Show_WithUnknownNumericId_ReturnsNotFoundError()
    {
        // arrange
        var context = CreateContext(unicode: true);

        // act
        var result = await context.RunAsync(["package", "show", "-i", "99"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "id=99 was not found");
    }

    private static CommandAppTestContext CreateContext(bool unicode)
    {
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase());
        context.Console.Profile.Width = 120;
        context.Console.Profile.Capabilities.Unicode = unicode;
        return context;
    }

    private static AppDbContext CreateDatabase()
    {
        var pkg = TestPackage.Create("Test.Package.1", 1, 2).SetOwner("DarthPedro").GetValue();
        var bare = TestPackage.Create("Bare.Package");
        var newHistory = TestPackage.Create("New.History");
        var quiet = TestPackage.Create("Quiet.Package");
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue(), CollectionEntity.Create("Blazor").GetValue()],
            [pkg, bare, newHistory, quiet],
            [Snapshot(pkg, 10, 100), Snapshot(pkg, 17, 195), Snapshot(pkg, 23, 300), Snapshot(pkg, 24, 329)]);

        db.PackageVersionSnapshots.AddRange(
            Version(pkg, "1.0.0", 1, 50), Version(pkg, "1.0.0", 24, 60),
            Version(pkg, "2.0.0", 20, 100), Version(pkg, "2.0.0", 24, 130),
            Version(newHistory, "3.0.0", 23, 10), Version(newHistory, "3.0.0", 24, 15),
            Version(quiet, "1.0.0", 1, 10));
        db.SaveChanges();
        return db;
    }

    private static PackageSnapshotEntity Snapshot(TrackedPackageEntity pkg, int day, long downloads) =>
        PackageSnapshotEntity.Create(downloads, pkg, new DateOnly(2026, 12, day));

    private static PackageVersionSnapshotEntity Version(
        TrackedPackageEntity pkg,
        string version,
        int day,
        long count) =>
        PackageVersionSnapshotEntity.Create(pkg, version, new DateOnly(2026, 12, day), count);
}
