using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using System.Globalization;
using System.Xml.Linq;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Schedule;

[TestClass]
public class WindowsTaskSchedulerTests
{
    private const string Create = "schtasks.exe /Create";
    private const string Query = "schtasks.exe /Query";
    private const string Delete = "schtasks.exe /Delete";
    private const string ProgramPath = @"C:\Users\me\.dotnet\tools\nu-port.exe";
    private static readonly XNamespace _ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
    private static readonly ScheduledRun _run = new(ProgramPath, new(12, 10), null, null);
    private static readonly TimeZoneInfo _zone = TestTimeZones.Pacific;
    private static readonly DateTime _winterNow = new(2026, 12, 27, 19, 0, 0, DateTimeKind.Utc);
    private static readonly ScheduleHost _host = new(ProgramPath, "config", "temp", null, null, null, _zone);

    [TestMethod]
    public void BuildTaskXml_WritesDailyHeadlessTask()
    {
        // arrange

        // act
        var xml = WindowsTaskScheduler.BuildTaskXml(_run, new DateOnly(2026, 12, 24), _zone);

        // assert
        var task = XDocument.Parse(xml).Root!;
        Assert.IsFalse(xml.StartsWith("<?xml", StringComparison.Ordinal));
        Assert.AreEqual("2026-12-24T12:10:00-08:00", task.Descendants(_ns + "StartBoundary").Single().Value);
        Assert.AreEqual("1", task.Descendants(_ns + "DaysInterval").Single().Value);
        Assert.AreEqual("conhost.exe", task.Descendants(_ns + "Command").Single().Value);
        Assert.AreEqual($"--headless {_run.CommandLine}", task.Descendants(_ns + "Arguments").Single().Value);
        Assert.AreEqual("true", task.Descendants(_ns + "StartWhenAvailable").Single().Value);
        Assert.AreEqual("false", task.Descendants(_ns + "DisallowStartIfOnBatteries").Single().Value);
        Assert.AreEqual("true", task.Descendants(_ns + "RunOnlyIfNetworkAvailable").Single().Value);
        Assert.AreEqual("InteractiveToken", task.Descendants(_ns + "LogonType").Single().Value);
    }

    [TestMethod]
    public void BuildTaskXml_DuringDaylightSaving_WritesDaylightOffset()
    {
        // arrange

        // act
        var xml = WindowsTaskScheduler.BuildTaskXml(_run, new DateOnly(2026, 7, 1), _zone);

        // assert
        var task = XDocument.Parse(xml).Root!;
        Assert.AreEqual("2026-07-01T12:10:00-07:00", task.Descendants(_ns + "StartBoundary").Single().Value);
    }

    [TestMethod]
    [DataRow("2026-12-24T20:10:00+00:00", "2026-12-27T19:00:00Z", 12, 10, DisplayName = "Stored as UTC, winter")]
    [DataRow("2026-12-24T20:10:00Z", "2026-12-27T19:00:00Z", 12, 10, DisplayName = "Z suffix, winter")]
    [DataRow("2026-12-24T12:10:00-08:00", "2026-12-27T19:00:00Z", 12, 10, DisplayName = "Local offset, winter")]
    [DataRow("2026-12-24T20:10:00+00:00", "2027-07-01T19:00:00Z", 13, 10, DisplayName = "Stored as UTC, summer")]
    public void ParseTaskXml_WithOffset_ShowsTodaysLocalClockTime(string start, string now, int hour, int minute)
    {
        // arrange
        var xml = TaskXml(null, "<Command>nu-port.exe</Command>", start);
        var utcNow = DateTime.Parse(now, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);

        // act
        var result = WindowsTaskScheduler.ParseTaskXml(xml, _zone, utcNow);

        // assert
        Assert.AreEqual(new TimeOnly(hour, minute), result.GetValue().Time);
    }

    [TestMethod]
    public void ParseTaskXml_WithBuiltTask_ReadsTimeAndCommand()
    {
        // arrange
        var xml = WindowsTaskScheduler.BuildTaskXml(_run with { Time = new(6, 5) }, new DateOnly(2026, 12, 24), _zone);

        // act
        var result = WindowsTaskScheduler.ParseTaskXml(xml, _zone, _winterNow);

        // assert
        Assert.IsTrue(result.IsSuccess);
        var info = result.GetValue();
        Assert.AreEqual(new TimeOnly(6, 5), info.Time);
        Assert.AreEqual(_run.CommandLine, info.Command);
        Assert.AreEqual(@"Task Scheduler: \nu-port daily snapshot", info.Location);
        Assert.IsTrue(info.Enabled);
    }

    [TestMethod]
    public void ParseTaskXml_WithDisabledTaskAndPlainCommand_ReadsBoth()
    {
        // arrange
        var xml = TaskXml("<Enabled>false</Enabled>", "<Command>nu-port.exe</Command><Arguments>snapshot</Arguments>");

        // act
        var result = WindowsTaskScheduler.ParseTaskXml(xml, _zone, _winterNow);

        // assert
        var info = result.GetValue();
        Assert.AreEqual(new TimeOnly(7, 30), info.Time);
        Assert.AreEqual("nu-port.exe snapshot", info.Command);
        Assert.IsFalse(info.Enabled);
    }

    [TestMethod]
    public void ParseTaskXml_WithoutSettingsOrArguments_IsEnabledWithCommandOnly()
    {
        // arrange
        var xml = TaskXml(null, "<Command>nu-port.exe</Command>");

        // act
        var result = WindowsTaskScheduler.ParseTaskXml(xml, _zone, _winterNow);

        // assert
        var info = result.GetValue();
        Assert.AreEqual("nu-port.exe", info.Command);
        Assert.IsTrue(info.Enabled);
    }

    [TestMethod]
    public void ParseTaskXml_WithSettingsButNoEnabled_IsEnabled()
    {
        // arrange
        var xml = TaskXml("<StartWhenAvailable>true</StartWhenAvailable>", "<Command>nu-port.exe</Command>");

        // act
        var result = WindowsTaskScheduler.ParseTaskXml(xml, _zone, _winterNow);

        // assert
        Assert.IsTrue(result.GetValue().Enabled);
    }

    [TestMethod]
    [DataRow("not xml", DisplayName = "Not XML")]
    [DataRow("<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\" />", DisplayName = "No trigger")]
    public void ParseTaskXml_WithUnreadableTask_ReturnsError(string xml)
    {
        // arrange

        // act
        var result = WindowsTaskScheduler.ParseTaskXml(xml, _zone, _winterNow);

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Schedule.Definition.Unreadable", result.GetErrors().Single().Code);
    }

    [TestMethod]
    public void Install_WithSuccess_RegistersTaskAndDeletesTempFile()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var files = new FakeFileSystemAdapter();
        var scheduler = new WindowsTaskScheduler(runner, files, _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        Assert.IsTrue(result.IsSuccess);
        var receipt = result.GetValue();
        Assert.AreEqual(new TimeOnly(12, 10), receipt.Schedule.Time);
        Assert.AreEqual(_run.CommandLine, receipt.Schedule.Command);
        Assert.IsFalse(receipt.Manual);
        Assert.IsEmpty(receipt.Notes);

        var path = files.Deleted.Single();
        Assert.StartsWith(Path.Combine("temp", "nu-port-task-"), path);
        Assert.AreEqual($"{Create} /TN nu-port daily snapshot /XML {path} /F", runner.Calls.Single());
        Assert.IsEmpty(files.Files);
    }

    [TestMethod]
    [DataRow("other.db", null, true, DisplayName = "Only in this shell")]
    [DataRow("other.db", "OTHER.DB", false, DisplayName = "Also a user variable")]
    public void Install_WithDatabaseOverride_NotesWhenTaskWontSeeIt(string database, string? userDatabase, bool note)
    {
        // arrange
        var host = _host with { UserDatabase = userDatabase };
        var scheduler = new WindowsTaskScheduler(new FakeProcessRunner(), new FakeFileSystemAdapter(), host);

        // act
        var result = scheduler.Install(_run with { Database = database });

        // assert
        Assert.AreEqual(note ? 1 : 0, result.GetValue().Notes.Count);
    }

    [TestMethod]
    public void Install_WhenSchTasksFails_ReturnsErrorAndDeletesTempFile()
    {
        // arrange
        var runner = new FakeProcessRunner().Returns(Create, 1, error: "ERROR: Access is denied.");
        var files = new FakeFileSystemAdapter();
        var scheduler = new WindowsTaskScheduler(runner, files, _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        Assert.IsTrue(result.IsFailure);
        StringAssert.Contains(result.GetErrors().Single().Message, "exit code 1: ERROR: Access is denied.");
        Assert.HasCount(1, files.Deleted);
    }

    [TestMethod]
    public void Install_WhenSchTasksFailsWithoutErrorText_ReportsOutput()
    {
        // arrange
        var runner = new FakeProcessRunner().Returns(Create, 2, output: "The task XML is malformed.");
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        StringAssert.Contains(result.GetErrors().Single().Message, "exit code 2: The task XML is malformed.");
    }

    [TestMethod]
    public void Install_WhenWriteFails_ReturnsError()
    {
        // arrange
        var runner = new FakeProcessRunner();
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(throwOnWrite: true), _host);

        // act
        var result = scheduler.Install(_run);

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.IsEmpty(runner.Calls);
    }

    [TestMethod]
    public void GetSchedule_WithInstalledTask_ReturnsSchedule()
    {
        // arrange
        // UTC has no daylight saving, so the result doesn't depend on today's date.
        var xml = WindowsTaskScheduler.BuildTaskXml(_run, new DateOnly(2026, 12, 24), TimeZoneInfo.Utc);
        var runner = new FakeProcessRunner().Returns(Query, 0, xml);
        var host = _host with { TimeZone = TimeZoneInfo.Utc };
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.AreEqual(new TimeOnly(12, 10), result.GetValue().Get().Time);
        Assert.AreEqual($"{Query} /TN nu-port daily snapshot /XML", runner.Calls.Single());
    }

    [TestMethod]
    public void GetSchedule_WithNoTask_ReturnsNone()
    {
        // arrange
        var runner = new FakeProcessRunner().Returns(Query, 1, error: "ERROR: The system cannot find the file.");
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.IsTrue(result.IsSuccess);
        Assert.IsTrue(result.GetValue().IsNone);
    }

    [TestMethod]
    public void GetSchedule_WhenSchTasksCannotStart_ReturnsError()
    {
        // arrange
        var runner = new FakeProcessRunner().Throws(Query);
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.GetSchedule();

        // assert
        Assert.IsTrue(result.IsFailure);
    }

    [TestMethod]
    public void Remove_WithInstalledTask_DeletesIt()
    {
        // arrange
        var xml = WindowsTaskScheduler.BuildTaskXml(_run, new DateOnly(2026, 12, 24), _zone);
        var runner = new FakeProcessRunner().Returns(Query, 0, xml);
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.AreEqual(ScheduleRemoval.Removed, result.GetValue());
        Assert.AreEqual($"{Delete} /TN nu-port daily snapshot /F", runner.Calls.Last());
    }

    [TestMethod]
    public void Remove_WithNoTask_ReturnsNotInstalled()
    {
        // arrange
        var runner = new FakeProcessRunner().Returns(Query, 1);
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.AreEqual(ScheduleRemoval.NotInstalled, result.GetValue());
        Assert.HasCount(1, runner.Calls);
    }

    [TestMethod]
    public void Remove_WhenDeleteFails_ReturnsError()
    {
        // arrange
        var xml = WindowsTaskScheduler.BuildTaskXml(_run, new DateOnly(2026, 12, 24), _zone);
        var runner = new FakeProcessRunner().Returns(Query, 0, xml).Returns(Delete, 1, error: "denied");
        var scheduler = new WindowsTaskScheduler(runner, new FakeFileSystemAdapter(), _host);

        // act
        var result = scheduler.Remove();

        // assert
        Assert.IsTrue(result.IsFailure);
    }

    private static string TaskXml(string? settings, string exec, string start = "2026-12-24T07:30:00") =>
        "<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
        $"<Triggers><CalendarTrigger><StartBoundary>{start}</StartBoundary></CalendarTrigger></Triggers>" +
        (settings is null ? string.Empty : $"<Settings>{settings}</Settings>") +
        $"<Actions><Exec>{exec}</Exec></Actions></Task>";
}
