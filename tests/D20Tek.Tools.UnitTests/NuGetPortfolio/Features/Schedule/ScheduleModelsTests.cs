using D20Tek.NuGet.Portfolio.Abstractions;
using D20Tek.NuGet.Portfolio.Features.Schedule;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using System.Globalization;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Schedule;

[TestClass]
public class ScheduleModelsTests
{
    private static readonly TimeOnly _time = new(12, 10);

    [TestMethod]
    public void ScheduledRun_Constructor_SetsPropertiesAndCommandLine()
    {
        // arrange

        // act
        var run = new ScheduledRun("/tools/nu-port", _time, "/data/nu-port.db", "/dotnet");

        // assert
        Assert.AreEqual("/tools/nu-port", run.ProgramPath);
        Assert.AreEqual(_time, run.Time);
        Assert.AreEqual("/data/nu-port.db", run.Database);
        Assert.AreEqual("/dotnet", run.DotNetRoot);
        Assert.AreEqual("\"/tools/nu-port\" snapshot add --all --quiet", run.CommandLine);
        Assert.AreEqual(_time, ScheduledRun.DefaultTime);
    }

    [TestMethod]
    public void ScheduledRun_With_ChangesAllProperties()
    {
        // arrange
        var run = new ScheduledRun("/tools/nu-port", _time, null, null);

        // act
        var changed = run with { ProgramPath = "/other", Time = new(6, 0), Database = "db", DotNetRoot = "root" };

        // assert
        Assert.AreNotSame(run, changed);
        Assert.AreEqual(new ScheduledRun("/other", new(6, 0), "db", "root"), changed);
    }

    [TestMethod]
    public void ScheduledRun_Equality_ComparesValues()
    {
        // arrange
        var run = new ScheduledRun("/tools/nu-port", _time, null, null);

        // act
        var same = new ScheduledRun("/tools/nu-port", _time, null, null);
        var different = new ScheduledRun("/tools/nu-port", new(6, 0), null, null);

        // assert
        Assert.AreEqual(run, same);
        Assert.AreNotEqual(run, different);
    }

    [TestMethod]
    public void ScheduleInfo_ConstructorWithAndEquality_Work()
    {
        // arrange
        var info = new ScheduleInfo(_time, "nu-port", "here", true);

        // act
        var changed = info with { Time = new(6, 0), Command = "other", Location = "there", Enabled = false };

        // assert
        Assert.AreEqual(_time, info.Time);
        Assert.AreEqual("nu-port", info.Command);
        Assert.AreEqual("here", info.Location);
        Assert.IsTrue(info.Enabled);
        Assert.AreEqual(new ScheduleInfo(new(6, 0), "other", "there", false), changed);
        Assert.AreNotEqual(info, changed);
    }

    [TestMethod]
    [DataRow("2026-12-24 09:00", "2026-12-24 12:10", DisplayName = "Later today")]
    [DataRow("2026-12-24 12:10", "2026-12-25 12:10", DisplayName = "At the time runs tomorrow")]
    [DataRow("2026-12-24 18:30", "2026-12-25 12:10", DisplayName = "After the time runs tomorrow")]
    public void ScheduleInfo_NextRun_ReturnsNextOccurrence(string now, string expected)
    {
        // arrange
        var info = new ScheduleInfo(_time, "nu-port", "here", true);

        // act
        var next = info.NextRun(DateTime.Parse(now, CultureInfo.InvariantCulture));

        // assert
        Assert.AreEqual(DateTime.Parse(expected, CultureInfo.InvariantCulture), next);
    }

    [TestMethod]
    public void ScheduleReceipt_ConstructorWithAndEquality_Work()
    {
        // arrange
        var info = new ScheduleInfo(_time, "nu-port", "here", true);
        string[] notes = ["note"];
        var receipt = new ScheduleReceipt(info, notes, false);

        // act
        var changed = receipt with { Schedule = info with { Enabled = false }, Notes = [], Manual = true };

        // assert
        Assert.AreEqual(info, receipt.Schedule);
        Assert.AreSame(notes, receipt.Notes);
        Assert.IsFalse(receipt.Manual);
        Assert.AreEqual(new ScheduleReceipt(info, notes, false), receipt);
        Assert.AreNotEqual(receipt, changed);
    }

    [TestMethod]
    public void ScheduleHost_ConstructorWithAndEquality_Work()
    {
        // arrange
        var host = new ScheduleHost("/tools/nu-port", "/config", "/tmp", "db", "user-db", "/dotnet", TimeZoneInfo.Utc);

        // act
        var changed = host with
        {
            ProcessPath = null,
            ConfigFolder = "c",
            TempFolder = "t",
            Database = null,
            UserDatabase = null,
            DotNetRoot = null,
            TimeZone = TestTimeZones.Pacific
        };

        // assert
        Assert.AreEqual("/tools/nu-port", host.ProcessPath);
        Assert.AreEqual("/config", host.ConfigFolder);
        Assert.AreEqual("/tmp", host.TempFolder);
        Assert.AreEqual("db", host.Database);
        Assert.AreEqual("user-db", host.UserDatabase);
        Assert.AreEqual("/dotnet", host.DotNetRoot);
        Assert.AreSame(TimeZoneInfo.Utc, host.TimeZone);
        Assert.AreEqual(new ScheduleHost(null, "c", "t", null, null, null, TestTimeZones.Pacific), changed);
        Assert.AreNotEqual(host, changed);
    }

    [TestMethod]
    public void ProcessResult_ConstructorWithAndEquality_Work()
    {
        // arrange
        var result = new ProcessResult(0, "out", "err");

        // act
        var changed = result with { ExitCode = 1, Output = "o", Error = "e" };

        // assert
        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("out", result.Output);
        Assert.AreEqual("err", result.Error);
        Assert.AreEqual(new ProcessResult(1, "o", "e"), changed);
        Assert.AreNotEqual(result, changed);
    }
}
