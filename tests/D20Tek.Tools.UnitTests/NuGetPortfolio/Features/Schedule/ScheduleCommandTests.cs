using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Schedule;

[TestClass]
public class ScheduleCommandTests
{
    private static readonly ScheduleHost _host = CommandAppContextFactory.TestHost;
    private static readonly string _storeFolder = Path.Combine(Path.GetDirectoryName(_host.ProcessPath)!, ".store");

    [TestMethod]
    public async Task Install_WithDefaults_SchedulesInstalledToolAt1210()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler();
        var files = new FakeFileSystemAdapter();
        files.Folders.Add(_storeFolder);
        var context = CreateContext(scheduler, files: files);

        // act
        var result = await context.RunAsync(["schedule", "install"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(new ScheduledRun(_host.ProcessPath!, new(12, 10), null, null), scheduler.InstalledRun);
        StringAssert.Contains(result.Output, "Daily at");
        StringAssert.Contains(result.Output, "Fake scheduler");
        StringAssert.Contains(result.Output, "Daily snapshot scheduled at 12:10.");
        Assert.DoesNotContain("Warning:", result.Output);
    }

    [TestMethod]
    public async Task Install_WithTimeAndEnvironment_PassesThemToScheduler()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler();
        var host = _host with { Database = "/data/nu-port.db", DotNetRoot = "/dotnet" };
        var context = CreateContext(scheduler, host);

        // act
        var result = await context.RunAsync(["sch", "i", "--time", "6:05"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(
            new ScheduledRun(_host.ProcessPath!, new(6, 5), "/data/nu-port.db", "/dotnet"),
            scheduler.InstalledRun);
        StringAssert.Contains(result.Output, "Daily snapshot scheduled at 06:05.");
    }

    [TestMethod]
    public async Task Install_FromBuildFolder_WarnsButInstalls()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler();
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["schedule", "install"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Warning:");
        StringAssert.Contains(result.Output, "not an installed");
        Assert.IsNotNull(scheduler.InstalledRun);
    }

    [TestMethod]
    public async Task Install_WithNotes_PrintsThem()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            InstallResult = run => new ScheduleReceipt(
                new ScheduleInfo(run.Time, run.CommandLine, "Fake", true), ["Run loginctl enable-linger."], false)
        };
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["schedule", "install"]);

        // assert
        StringAssert.Contains(result.Output, "Note: Run loginctl enable-linger.");
    }

    [TestMethod]
    public async Task Install_WithManualScheduler_PrintsCrontabLine()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            InstallResult = run => new ScheduleReceipt(
                new ScheduleInfo(run.Time, "10 12 * * * nu-port", "crontab", false), ["Add this line:"], true)
        };
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["schedule", "install"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Add this line:");
        StringAssert.Contains(result.Output, "    10 12 * * * nu-port");
        StringAssert.Contains(result.Output, "Add the line above to your crontab to finish.");
        Assert.DoesNotContain("Daily at", result.Output);
    }

    [TestMethod]
    public async Task Install_WhenSchedulerFails_ReturnsError()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            InstallResult = _ => Result<ScheduleReceipt>.Failure(
                Errors.SchedulerCommandFailed("schtasks.exe /Create", 1, "Access is denied."))
        };
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["schedule", "install"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "Access is denied.");
    }

    [TestMethod]
    [DataRow(null, "Can't tell where nu-port is running from.", DisplayName = "No process path")]
    [DataRow("", "Can't tell where nu-port is running from.", DisplayName = "Empty process path")]
    [DataRow("/usr/share/dotnet/dotnet", "running through 'dotnet'", DisplayName = "dotnet host")]
    // forward slashes are a path separator on every OS, so this row behaves the same in CI on Linux.
    [DataRow("C:/Program Files/dotnet/DOTNET.exe", "running through 'dotnet'", DisplayName = "dotnet.exe host")]
    public async Task Install_WithUnschedulableProgram_ReturnsError(string? processPath, string message)
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler();
        var context = CreateContext(scheduler, _host with { ProcessPath = processPath });

        // act
        var result = await context.RunAsync(["schedule", "install"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, message);
        Assert.IsNull(scheduler.InstalledRun);
    }

    [TestMethod]
    [DataRow("25:00", DisplayName = "Hour out of range")]
    [DataRow("6pm", DisplayName = "12-hour clock")]
    [DataRow("12:10:30", DisplayName = "Seconds")]
    public async Task Install_WithInvalidTime_ReturnsError(string time)
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler();
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["schedule", "install", "--time", time]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "--time must be a 24-hour time");
        Assert.IsNull(scheduler.InstalledRun);
    }

    [TestMethod]
    public async Task Status_WithScheduleAndRuns_ShowsBoth()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            ScheduleResult = Optional<ScheduleInfo>.Some(new(new(12, 10), "nu-port snapshot", "Fake", true))
        };
        var db = InMemoryDbContext.Create();
        db.SnapshotRuns.AddRange(
            SnapshotRunEntity.Create(new DateTime(2026, 12, 23, 12, 10, 0), "all", 52, 0, 3, []),
            SnapshotRunEntity.Create(new DateTime(2026, 12, 24, 12, 10, 0), "all", 50, 2, 1, ["Timeout [Alpha]", "x"]));
        db.SaveChanges();
        var context = CreateContext(scheduler, db: db);

        // act
        var result = await context.RunAsync(["schedule", "status"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "nu-port snapshot");
        StringAssert.Contains(result.Output, "Next run");
        StringAssert.Contains(result.Output, "Recent snapshot runs");
        StringAssert.Contains(result.Output, "Timeout [Alpha]");
        Assert.IsLessThan(
            result.Output.IndexOf("2026-12-23 12:10", StringComparison.Ordinal),
            result.Output.IndexOf("2026-12-24 12:10", StringComparison.Ordinal));
        StringAssert.Contains(result.Output, "The daily snapshot schedule is installed.");
    }

    [TestMethod]
    public async Task Status_WithRuns_ShowsNuGetDataTimeAndStaleRuns()
    {
        // arrange
        var asOf = new DateTime(2026, 12, 30, 5, 57, 0);
        var db = InMemoryDbContext.Create();
        db.SnapshotRuns.AddRange(
            SnapshotRunEntity.Create(new DateTime(2026, 12, 28, 12, 10, 0), "all", 53, 0, 3, []),
            SnapshotRunEntity.Create(new DateTime(2026, 12, 29, 12, 10, 0), "all", 53, 0, 0, [], isStale: true),
            SnapshotRunEntity.Create(new DateTime(2026, 12, 30, 12, 10, 0), "all", 53, 0, 4, [], asOf),
            SnapshotRunEntity.Create(new DateTime(2026, 12, 31, 12, 10, 0), "all", 53, 0, 0, [], asOf, true));
        db.SaveChanges();
        var context = CreateContext(new FakeSnapshotScheduler(), db: db);

        // act
        var result = await context.RunAsync(["schedule", "status"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "nuget.org data");
        StringAssert.Contains(result.Output, "2026-12-30 05:57 stale");
        StringAssert.Contains(result.Output, "no change");
        var lines = result.Output.Split('\n');
        StringAssert.Contains(lines.Single(l => l.Contains("2026-12-30 12:10")), "2026-12-30 05:57 ");
        Assert.DoesNotContain("stale", lines.Single(l => l.Contains("2026-12-30 12:10")));
        StringAssert.Contains(lines.Single(l => l.Contains("2026-12-28 12:10")), " - ");
    }

    [TestMethod]
    public async Task Status_WithDisabledSchedule_SaysSo()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            ScheduleResult = Optional<ScheduleInfo>.Some(new(new(12, 10), "nu-port snapshot", "Fake", false))
        };
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["sch", "st"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "disabled");
        StringAssert.Contains(result.Output, "installed but disabled.");
    }

    [TestMethod]
    public async Task Status_WithNoScheduleOrRuns_SaysNotInstalled()
    {
        // arrange
        var context = CreateContext(new FakeSnapshotScheduler());

        // act
        var result = await context.RunAsync(["schedule", "status"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "No snapshot runs recorded yet.");
        StringAssert.Contains(result.Output, "No daily snapshot schedule is installed.");
        Assert.DoesNotContain("Next run", result.Output);
    }

    [TestMethod]
    public async Task Status_WhenSchedulerFails_ReturnsError()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            ScheduleResult = Result<Optional<ScheduleInfo>>.Failure(Errors.ScheduleDefinitionUnreadable)
        };
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["schedule", "status"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "The installed schedule can't be read.");
    }

    [TestMethod]
    [DataRow((int)ScheduleRemoval.Removed, "Removed the daily snapshot schedule.")]
    [DataRow((int)ScheduleRemoval.NotInstalled, "nothing to remove")]
    [DataRow((int)ScheduleRemoval.Manual, "Run 'crontab -e' and delete")]
    public async Task Remove_ReportsWhatHappened(int removal, string message)
    {
        // arrange
        var context = CreateContext(new FakeSnapshotScheduler { RemoveResult = (ScheduleRemoval)removal });

        // act
        var result = await context.RunAsync(["schedule", "remove"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, message);
    }

    [TestMethod]
    public async Task Remove_WhenSchedulerFails_ReturnsError()
    {
        // arrange
        var scheduler = new FakeSnapshotScheduler
        {
            RemoveResult = Result<ScheduleRemoval>.Failure(
                Errors.SchedulerCommandFailed("schtasks.exe /Delete", 1, "denied"))
        };
        var context = CreateContext(scheduler);

        // act
        var result = await context.RunAsync(["sch", "rm"]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "denied");
    }

    private static CommandAppTestContext CreateContext(
        FakeSnapshotScheduler scheduler,
        ScheduleHost? host = null,
        FakeFileSystemAdapter? files = null,
        AppDbContext? db = null) =>
        CommandAppContextFactory.CreateWithMemoryDb(db, files, scheduler, host)
                                .ToIdentity()
                                .Iter(c => c.Console.Profile.Width = 200)
                                .Get();
}
