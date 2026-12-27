using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using System.Globalization;
using System.Text.Json;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Export;

[TestClass]
public class ExportSnapshotsCommandTests
{
    private static readonly string _folder = Path.Combine(Path.GetTempPath(), "nu-port-export-tests");
    private static readonly string _csvPath = Path.Combine(_folder, "downloads.csv");
    private static readonly string _jsonPath = Path.Combine(_folder, "downloads.json");

    [TestMethod]
    public async Task Export_WithAllAsCsv_WritesEveryPackageSortedByPackageAndDate()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", _csvPath]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(
            "packageId,date,downloads\r\n" +
            "Alpha,2026-12-22,1000\r\nAlpha,2026-12-23,1200\r\nbeta,2026-12-23,50\r\nGamma,2026-12-23,7\r\n",
            files.Files[_csvPath]);
        CollectionAssert.Contains(files.Folders, _folder);
        StringAssert.Contains(result.Output, "Exported 4 rows for 3 packages");
    }

    [TestMethod]
    public async Task Export_WithCollectionAsJson_WritesCollectionPackages()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "-c", "1", "-o", _jsonPath]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        var items = JsonDocument.Parse(files.Files[_jsonPath]).RootElement;
        Assert.AreEqual(3, items.GetArrayLength());
        Assert.AreEqual("Alpha", items[0].GetProperty("packageId").GetString());
        Assert.AreEqual("2026-12-22", items[0].GetProperty("date").GetString());
        Assert.AreEqual(1000, items[0].GetProperty("downloads").GetInt64());
        StringAssert.Contains(result.Output, "Exported 3 rows for 2 packages");
    }

    [TestMethod]
    public async Task Export_WithVersionsAsCsv_WritesVersionRows()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "-c", "1", "-o", _csvPath, "--versions"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(
            "packageId,version,date,downloads\r\n" +
            "Alpha,1.0.0,2026-12-22,600\r\nAlpha,1.0.0,2026-12-23,610\r\nAlpha,2.0.0,2026-12-23,590\r\n",
            files.Files[_csvPath]);
    }

    [TestMethod]
    public async Task Export_WithVersionsAsJsonForAll_IncludesPackagesOutsideCollections()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", _jsonPath, "--versions"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        var items = JsonDocument.Parse(files.Files[_jsonPath]).RootElement;
        Assert.AreEqual(4, items.GetArrayLength());
        Assert.AreEqual("Gamma", items[3].GetProperty("packageId").GetString());
        Assert.AreEqual("0.1.0", items[3].GetProperty("version").GetString());
    }

    [TestMethod]
    public async Task Export_WithDateRange_WritesOnlyDaysInRange()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(
            ["snapshot", "export", "--all", "-o", _csvPath, "--from", "2026-12-23", "--to", "2026-12-23"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.DoesNotContain("2026-12-22", files.Files[_csvPath]);
        StringAssert.Contains(result.Output, "Exported 3 rows");
    }

    [TestMethod]
    public async Task Export_WithFormatOption_OverridesExtension()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);
        var path = Path.Combine(_folder, "downloads.txt");

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", path, "-f", "json"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual(4, JsonDocument.Parse(files.Files[path]).RootElement.GetArrayLength());
    }

    [TestMethod]
    public async Task Export_WithUnknownExtension_ReturnsFormatError()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", Path.Combine(_folder, "d.txt")]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "Can't tell the export format");
        Assert.IsEmpty(files.Files);
    }

    [TestMethod]
    public async Task Export_WithExistingFile_RefusesWithoutForce()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        files.Files[_csvPath] = "old";
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", _csvPath]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "--force");
        Assert.AreEqual("old", files.Files[_csvPath]);
    }

    [TestMethod]
    public async Task Export_WithExistingFileAndForce_OverwritesIt()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        files.Files[_csvPath] = "old";
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", _csvPath, "--force"]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.StartsWith(files.Files[_csvPath], "packageId,date,downloads");
    }

    [TestMethod]
    public async Task Export_WithEmptyCollection_WritesHeaderOnly()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);

        // act
        var result = await context.RunAsync(["snapshot", "export", "-c", "2", "-o", _csvPath]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        Assert.AreEqual("packageId,date,downloads\r\n", files.Files[_csvPath]);
        StringAssert.Contains(result.Output, "Exported 0 rows for 0 packages");
    }

    [TestMethod]
    public async Task Export_WithoutScope_PromptsForCollection()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);
        context.Console.TestInput.PushTextWithEnter("1");

        // act
        var result = await context.RunAsync(["snapshot", "x", "-o", _csvPath]);

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(result.Output, "Enter the collection id:");
        StringAssert.Contains(result.Output, "for 2 packages");
    }

    [TestMethod]
    public async Task Export_InGermanCulture_WritesInvariantNumbersAndIsoDates()
    {
        // arrange
        var files = new FakeFileSystemAdapter();
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), files);
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");

        // act
        CommandAppResult result;
        try
        {
            result = await context.RunAsync(["snapshot", "export", "--all", "-o", _csvPath]);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        // assert
        Assert.AreEqual(Globals.S_OK, result.ExitCode);
        StringAssert.Contains(files.Files[_csvPath], "Alpha,2026-12-23,1200\r\n");
    }

    [TestMethod]
    public async Task Export_WhenWriteFails_ReturnsError()
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), new FakeFileSystemAdapter(true));

        // act
        var result = await context.RunAsync(["snapshot", "export", "--all", "-o", _csvPath]);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, "Disk is full.");
    }

    [TestMethod]
    [DataRow(new[] { "snapshot", "export", "--all" }, "--output is required.")]
    [DataRow(new[] { "snapshot", "export", "--all", "-o", "x.csv", "--from", "2026-12-24", "--to", "2026-12-23" },
             "--from must be on or before --to.")]
    [DataRow(new[] { "snapshot", "export", "--all", "-c", "1", "-o", "x.csv" }, "Use either --collection-id or --all")]
    [DataRow(new[] { "snapshot", "export", "-c", "99", "-o", "x.csv" }, "id=99 was not found")]
    public async Task Export_WithInvalidOptions_ReturnsError(string[] args, string message)
    {
        // arrange
        var context = CommandAppContextFactory.CreateWithMemoryDb(CreateDatabase(), new FakeFileSystemAdapter());

        // act
        var result = await context.RunAsync(args);

        // assert
        Assert.AreEqual(Globals.E_FAIL, result.ExitCode);
        StringAssert.Contains(result.Output, message);
    }

    private static AppDbContext CreateDatabase()
    {
        var alpha = TestPackage.Create("Alpha", 1);
        var beta = TestPackage.Create("beta", 1);
        var gamma = TestPackage.Create("Gamma");
        var db = InMemoryDbContext.InitializeDatabase(
            [CollectionEntity.Create("Default").GetValue(), CollectionEntity.Create("Empty").GetValue()],
            [gamma, beta, alpha],
            [Snapshot(alpha, 23, 1_200), Snapshot(alpha, 22, 1_000), Snapshot(beta, 23, 50), Snapshot(gamma, 23, 7)]);

        db.PackageVersionSnapshots.AddRange(
            Version(alpha, "2.0.0", 23, 590),
            Version(alpha, "1.0.0", 23, 610),
            Version(alpha, "1.0.0", 22, 600),
            Version(gamma, "0.1.0", 23, 7));
        db.SaveChanges();
        return db;
    }

    private static PackageSnapshotEntity Snapshot(TrackedPackageEntity pkg, int day, long downloads) =>
        PackageSnapshotEntity.Create(downloads, pkg, new DateOnly(2026, 12, day));

    private static PackageVersionSnapshotEntity Version(
        TrackedPackageEntity pkg,
        string version,
        int day,
        long downloads) =>
        PackageVersionSnapshotEntity.Create(pkg, version, new DateOnly(2026, 12, day), downloads);
}
