using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Schedule;

[TestClass]
public class SystemdSchedulerTests
{
    private const string Systemctl = "systemctl --user";
    private const string ProgramPath = "/home/me/.dotnet/tools/nu-port";
    private static readonly ScheduledRun _run = new(ProgramPath, new(12, 10), null, null);
    private static readonly ScheduleHost _host =
        new(ProgramPath, "/home/me/.config", "/tmp", null, null, null, TimeZoneInfo.Utc);
    private static readonly string _folder = Path.Combine("/home/me/.config", "systemd", "user");
    private static readonly string _service = Path.Combine(_folder, "nu-port-snapshot.service");
    private static readonly string _timer = Path.Combine(_folder, "nu-port-snapshot.timer");

    [TestMethod]
    public void BuildService_WithoutEnvironment_RunsQuietSnapshot()
    {
        // arrange

        // act
        var unit = SystemdScheduler.BuildService(_run);

        // assert
        Assert.AreEqual(
            "[Unit]\nDescription=nu-port daily download snapshot\n\n[Service]\nType=oneshot\n" +
            $"ExecStart=\"{ProgramPath}\" snapshot add --all --quiet\n",
            unit);
    }

    [TestMethod]
    public void BuildService_WithEnvironment_PassesDatabaseAndDotNetRoot()
    {
        // arrange
        var run = _run with { Database = "/data/nu-port.db", DotNetRoot = "/home/me/.dotnet" };

        // act
        var unit = SystemdScheduler.BuildService(run);

        // assert
        StringAssert.Contains(unit, "Environment=\"NU_PORT_DB=/data/nu-port.db\"\n");
        StringAssert.Contains(unit, "Environment=\"DOTNET_ROOT=/home/me/.dotnet\"\n");
    }

    [TestMethod]
    public void BuildTimer_RunsDailyAtTimeAndCatchesUp()
    {
        // arrange

        // act
        var unit = SystemdScheduler.BuildTimer(new TimeOnly(6, 5));

        // assert
        StringAssert.Contains(unit, "[Timer]\nOnCalendar=*-*-* 06:05:00\nPersistent=true\n");
        StringAssert.Contains(unit, "[Install]\nWantedBy=timers.target\n");
    }

    [TestMethod]
    public void Install_WithSuccess_WritesUnitsAndEnablesTimer()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var files = new FakeFileSystemAdapter();
        var scheduler = new SystemdScheduler(runner, files, _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        Assert.IsTrue(result.IsSuccess);
        var receipt = result.GetValue();
        Assert.AreEqual($"systemd user timer: {_timer}", receipt.Schedule.Location);
        StringAssert.Contains(receipt.Notes.Single(), "loginctl enable-linger");
        CollectionAssert.Contains(files.Folders, _folder);
        Assert.AreEqual(SystemdScheduler.BuildService(_run), files.Files[_service]);
        Assert.AreEqual(SystemdScheduler.BuildTimer(_run.Time), files.Files[_timer]);
        CollectionAssert.AreEqual(
            new[] { $"{Systemctl} daemon-reload", $"{Systemctl} enable --now nu-port-snapshot.timer" },
            runner.Calls);
    }

    [TestMethod]
    [DataRow("systemctl --user daemon-reload", 1, DisplayName = "Reload fails")]
    [DataRow("systemctl --user enable", 2, DisplayName = "Enable fails")]
    public void Install_WhenSystemctlFails_ReturnsError(string failing, int calls)
    {
        // arrange
        var runner = new FakeProcessRunner().Returns(failing, 1, error: "Failed to connect to bus");
        var scheduler = new SystemdScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        Assert.IsTrue(result.IsFailure);
        StringAssert.Contains(result.GetErrors().Single().Message, "Failed to connect to bus");
        Assert.HasCount(calls, runner.Calls);
    }

    [TestMethod]
    public void Install_WhenWriteFails_ReturnsErrorWithoutSystemctl()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var scheduler = new SystemdScheduler(runner, new FakeFileSystemAdapter(throwOnWrite: true), _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.IsEmpty(runner.Calls);
    }

    [TestMethod]
    public void GetSchedule_WithNoTimer_ReturnsNone()
    {
        // arrange
        var scheduler = new SystemdScheduler(new FakeProcessRunner(), new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.IsTrue(result.GetValue().IsNone);
    }

    [TestMethod]
    [DataRow(0, true, DisplayName = "Enabled")]
    [DataRow(1, false, DisplayName = "Disabled")]
    public void GetSchedule_WithUnits_ReadsTimeCommandAndEnabled(int exitCode, bool enabled)
    {
        // arrange
        var runner = new FakeProcessRunner().Returns($"{Systemctl} is-enabled", exitCode);
        var files = InstalledFiles(_run with { Time = new(18, 30) });
        var scheduler = new SystemdScheduler(runner, files, _host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        var info = result.GetValue().Get();
        Assert.AreEqual(new TimeOnly(18, 30), info.Time);
        Assert.AreEqual(_run.CommandLine, info.Command);
        Assert.AreEqual(enabled, info.Enabled);
        Assert.AreEqual($"{Systemctl} is-enabled --quiet nu-port-snapshot.timer", runner.Calls.Single());
    }

    [TestMethod]
    [DataRow("[Timer]\nPersistent=true\n", "ExecStart=nu-port\n", DisplayName = "No calendar")]
    [DataRow("OnCalendar=*-*-* noon\n", "ExecStart=nu-port\n", DisplayName = "Bad time")]
    [DataRow("OnCalendar=*-*-* 12:10:00\n", "[Service]\n", DisplayName = "No command")]
    public void GetSchedule_WithUnreadableUnits_ReturnsError(string timer, string service)
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        files.Files[_timer] = timer;
        files.Files[_service] = service;
        var scheduler = new SystemdScheduler(new FakeProcessRunner(), files, _host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.AreEqual("Schedule.Definition.Unreadable", result.GetErrors().Single().Code);
    }

    [TestMethod]
    public void GetSchedule_WhenSystemctlCannotStart_ReturnsError()
    {
        // arrange
        var runner = new FakeProcessRunner().Throws(Systemctl);
        var scheduler = new SystemdScheduler(runner, InstalledFiles(_run), _host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.IsTrue(result.IsFailure);
    }

    [TestMethod]
    public void Remove_WithUnits_DisablesTimerAndDeletesFiles()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var files = InstalledFiles(_run);
        var scheduler = new SystemdScheduler(runner, files, _host);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.AreEqual(ScheduleRemoval.Removed, result.GetValue());
        Assert.IsEmpty(files.Files);
        CollectionAssert.AreEqual(
            new[] { $"{Systemctl} disable --now nu-port-snapshot.timer", $"{Systemctl} daemon-reload" },
            runner.Calls);
    }

    [TestMethod]
    public void Remove_WithNoUnits_ReturnsNotInstalled()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var scheduler = new SystemdScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.AreEqual(ScheduleRemoval.NotInstalled, result.GetValue());
        Assert.IsEmpty(runner.Calls);
    }

    [TestMethod]
    public void Remove_WhenDisableFails_KeepsFiles()
    {
        // arrange
        var runner = new FakeProcessRunner().Returns($"{Systemctl} disable", 1, error: "No such unit");
        var files = InstalledFiles(_run);
        var scheduler = new SystemdScheduler(runner, files, _host);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.HasCount(2, files.Files);
    }

    private static FakeFileSystemAdapter InstalledFiles(ScheduledRun run)
    {
        var files = new FakeFileSystemAdapter();
        files.Files[_timer] = SystemdScheduler.BuildTimer(run.Time);
        files.Files[_service] = SystemdScheduler.BuildService(run);
        return files;
    }
}
