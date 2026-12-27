using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Schedule;

[TestClass]
public class CronSchedulerTests
{
    private const string ProgramPath = "/Users/me/.dotnet/tools/nu-port";
    private static readonly ScheduledRun _run = new(ProgramPath, new(12, 10), null, null);
    private static readonly string _line = $"10 12 * * * \"{ProgramPath}\" snapshot add --all --quiet";

    [TestMethod]
    public void BuildLine_WithoutEnvironment_RunsDaily()
    {
        // arrange

        // act
        var line = CronScheduler.BuildLine(_run);

        // assert
        Assert.AreEqual(_line, line);
    }

    [TestMethod]
    public void BuildLine_WithEnvironment_SetsVariablesFirst()
    {
        // arrange
        var run = _run with { Time = new(6, 5), Database = "/data/nu-port.db", DotNetRoot = "/usr/local/share/dotnet" };

        // act
        var line = CronScheduler.BuildLine(run);

        // assert
        Assert.AreEqual(
            $"5 6 * * * NU_PORT_DB=\"/data/nu-port.db\" DOTNET_ROOT=\"/usr/local/share/dotnet\" {run.CommandLine}",
            line);
    }

    [TestMethod]
    public void Install_ReturnsManualStepWithoutRunningAnything()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var scheduler = new CronScheduler(runner);

        // act
        var result = scheduler.Install(_run);

        // assert
        var receipt = result.GetValue();
        Assert.IsTrue(receipt.Manual);
        Assert.AreEqual(_line, receipt.Schedule.Command);
        Assert.AreEqual(_line, receipt.Notes[1]);
        StringAssert.Contains(receipt.Notes[0], "crontab -e");
        Assert.IsEmpty(runner.Calls);
    }

    [TestMethod]
    public void GetSchedule_WithMatchingLine_ReturnsSchedule()
    {
        // arrange
        var crontab = "# m h dom mon dow command\n0 3 * * * /usr/bin/backup\n" + _line.Replace("10 12", "30 18") + "\n";
        var runner = new FakeProcessRunner().Returns("crontab -l", 0, crontab);
        var scheduler = new CronScheduler(runner);

        // act
        var result = scheduler.GetSchedule();

        // assert
        var info = result.GetValue().Get();
        Assert.AreEqual(new TimeOnly(18, 30), info.Time);
        Assert.AreEqual(_run.CommandLine, info.Command);
        Assert.AreEqual("crontab", info.Location);
    }

    [TestMethod]
    [DataRow(0, "0 3 * * * /usr/bin/backup\n", DisplayName = "No nu-port line")]
    [DataRow(0, "# 10 12 * * * nu-port snapshot add --all --quiet\n", DisplayName = "Commented out")]
    [DataRow(1, "", DisplayName = "No crontab")]
    public void GetSchedule_WithoutMatchingLine_ReturnsNone(int exitCode, string crontab)
    {
        // arrange
        var runner = new FakeProcessRunner().Returns("crontab -l", exitCode, crontab);
        var scheduler = new CronScheduler(runner);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.IsTrue(result.GetValue().IsNone);
    }

    [TestMethod]
    public void GetSchedule_WhenCrontabCannotStart_ReturnsError()
    {
        // arrange
        var scheduler = new CronScheduler(new FakeProcessRunner().Throws("crontab"));

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.IsTrue(result.IsFailure);
    }

    [TestMethod]
    [DataRow(true, (int)ScheduleRemoval.Manual, DisplayName = "Line present")]
    [DataRow(false, (int)ScheduleRemoval.NotInstalled, DisplayName = "No line")]
    public void Remove_NeverEditsCrontab(bool installed, int expected)
    {
        // arrange
        var runner = new FakeProcessRunner().Returns("crontab -l", 0, installed ? _line : string.Empty);
        var scheduler = new CronScheduler(runner);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.AreEqual((ScheduleRemoval)expected, result.GetValue());
        Assert.AreEqual("crontab -l", runner.Calls.Single());
    }

    [TestMethod]
    [DataRow((int)SchedulePlatform.Windows, typeof(WindowsTaskScheduler))]
    [DataRow((int)SchedulePlatform.Linux, typeof(SystemdScheduler))]
    [DataRow((int)SchedulePlatform.MacOS, typeof(CronScheduler))]
    public void SnapshotScheduler_Create_PicksSchedulerForPlatform(int platform, Type expected)
    {
        // arrange
        var host = new ScheduleHost(ProgramPath, "/config", "/tmp", null, null, null, TimeZoneInfo.Utc);
        var runner = new FakeProcessRunner();

        // act
        var scheduler = SnapshotScheduler.Create((SchedulePlatform)platform, runner, new FakeFileSystemAdapter(), host);

        // assert
        Assert.IsInstanceOfType(scheduler, expected);
    }
}
