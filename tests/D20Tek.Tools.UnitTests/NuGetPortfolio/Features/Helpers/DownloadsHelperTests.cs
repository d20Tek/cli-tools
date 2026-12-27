using D20Tek.NuGet.Portfolio;
using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Features.Helpers;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Features.Helpers;

[TestClass]
public class DownloadsHelperTests
{
    private static readonly TrackedPackageEntity[] _packages =
    [
        TestPackage.Create("Test.Package.1", 1),
        TestPackage.Create("Test.Package.2", 1),
        TestPackage.Create("Test.Package.3", 1),
    ];

    [TestMethod]
    public async Task RetrieveDownloadSnapshots_WithAllPackagesFound_ReturnsAllSucceeded()
    {
        // arrange
        var client = new FakeNuGetSearchClient(42);

        // act
        var result = await client.RetrieveDownloadSnapshots(_packages);

        // assert
        var downloads = result.GetValue();
        Assert.HasCount(3, downloads.Succeeded);
        Assert.IsEmpty(downloads.Failed);
        Assert.IsFalse(downloads.HasFailures);
        Assert.IsFalse(downloads.AllFailed);
    }

    [TestMethod]
    public async Task RetrieveDownloadSnapshots_WithOneMissingPackage_ReturnsSucceededAndFailed()
    {
        // arrange
        var client = new MappedNuGetSearchClient(new() { ["Test.Package.1"] = 10, ["Test.Package.3"] = 30 });

        // act
        var result = await client.RetrieveDownloadSnapshots(_packages);

        // assert
        var downloads = result.GetValue();
        CollectionAssert.AreEqual(new long[] { 10, 30 }, downloads.Succeeded.Select(s => s.Downloads).ToArray());
        Assert.HasCount(1, downloads.Failed);
        Assert.Contains("Test.Package.2", downloads.Failed[0].Message);
        Assert.IsTrue(downloads.HasFailures);
        Assert.IsFalse(downloads.AllFailed);
    }

    [TestMethod]
    public async Task RetrieveDownloadSnapshots_WithNoPackages_ReturnsEmptyResults()
    {
        // arrange
        var client = new ErrorNuGetSearchClient();

        // act
        var result = await client.RetrieveDownloadSnapshots([]);

        // assert
        var downloads = result.GetValue();
        Assert.IsEmpty(downloads.Succeeded);
        Assert.IsEmpty(downloads.Failed);
        Assert.IsFalse(downloads.AllFailed);
    }

    [TestMethod]
    public async Task RenderDownloadResultsAsync_WithAllSucceeded_RendersTableAndSuccess()
    {
        // arrange
        var console = new TestConsole();
        var results = await new FakeNuGetSearchClient(42).RetrieveDownloadSnapshots(_packages);

        // act
        var code = await Task.FromResult(results)
            .RenderDownloadResultsAsync(console, s => $"Done for {s.Succeeded.Length}.");

        // assert
        Assert.AreEqual(Globals.S_OK, code);
        Assert.Contains("Test.Package.1", console.Output);
        Assert.Contains("126", console.Output);
        Assert.Contains("Success: Done for 3.", console.Output);
        Assert.DoesNotContain("Error:", console.Output);
    }

    [TestMethod]
    public async Task RenderDownloadResultsAsync_WithSomeFailed_RendersTableErrorsAndWarning()
    {
        // arrange
        var console = new TestConsole();
        var client = new MappedNuGetSearchClient(new() { ["Test.Package.2"] = 20 });
        var results = await client.RetrieveDownloadSnapshots(_packages);

        // act
        var code = await Task.FromResult(results)
            .RenderDownloadResultsAsync(console, s => $"Done for {s.Succeeded.Length}.");

        // assert
        Assert.AreEqual(Globals.S_PARTIAL, code);
        Assert.Contains("Test.Package.2", console.Output);
        Assert.Contains("Error: Package with id=Test.Package.1 not found.", console.Output);
        Assert.Contains("Error: Package with id=Test.Package.3 not found.", console.Output);
        Assert.Contains("Warning: Done for 1. 2 packages failed.", console.Output);
    }

    [TestMethod]
    public async Task RenderDownloadResultsAsync_WithAllFailed_RendersOnlyErrors()
    {
        // arrange
        var console = new TestConsole();
        var results = await new ErrorNuGetSearchClient().RetrieveDownloadSnapshots(_packages);

        // act
        var code = await Task.FromResult(results).RenderDownloadResultsAsync(
            console,
            [ExcludeFromCodeCoverage] (s) => $"Done for {s.Succeeded.Length}.");

        // assert
        Assert.AreEqual(Globals.E_FAIL, code);
        Assert.Contains("Error: Package with id=Test.Package.1 not found.", console.Output);
        Assert.Contains("Error: Package with id=Test.Package.3 not found.", console.Output);
        Assert.DoesNotContain("Collection package downloads", console.Output);
    }

    [TestMethod]
    public async Task RenderDownloadResultsAsync_WithFailedResult_RendersError()
    {
        // arrange
        var console = new TestConsole();
        var result = Result<DownloadResults>.Failure(Error.NotFound("Test.NotFound", "Collection not found."));

        // act
        var code = await Task.FromResult(result).RenderDownloadResultsAsync(
            console,
            [ExcludeFromCodeCoverage] (s) => $"Done for {s.Succeeded.Length}.");

        // assert
        Assert.AreEqual(Globals.E_FAIL, code);
        Assert.Contains("Error: Collection not found.", console.Output);
    }

    [TestMethod]
    public async Task RetrieveDownloadSnapshots_WithOwners_QueriesEachOwnerOnceAndLooksUpTheRest()
    {
        // arrange
        TrackedPackageEntity[] packages =
        [
            Owned("A.One", "DarthPedro"),
            Owned("A.Two", "darthpedro"),
            Owned("B.One", "Other"),
            TestPackage.Create("NoOwner"),
        ];
        var client = new MappedNuGetSearchClient(
            new() { ["A.One"] = 1, ["A.Two"] = 2, ["B.One"] = 3, ["NoOwner"] = 4 },
            new() { ["DarthPedro"] = ["A.One", "A.Two"], ["Other"] = ["B.One"] });

        // act
        var result = await client.RetrieveDownloadSnapshots(packages);

        // assert
        var downloads = result.GetValue().Succeeded.Select(s => s.Downloads).ToArray();
        CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4 }, downloads);
        CollectionAssert.AreEqual(new[] { "DarthPedro", "Other" }, client.OwnerRequests);
        CollectionAssert.AreEqual(new[] { "NoOwner" }, client.PackageRequests);
    }

    [TestMethod]
    public async Task RetrieveDownloadSnapshots_WithPackageMissingFromOwnerResults_FallsBackToSingleLookup()
    {
        // arrange
        TrackedPackageEntity[] packages = [Owned("A.One", "DarthPedro"), Owned("Moved.Package", "DarthPedro")];
        var client = new MappedNuGetSearchClient(
            new() { ["A.One"] = 1, ["Moved.Package"] = 5 },
            new() { ["DarthPedro"] = ["A.One"] });

        // act
        var result = await client.RetrieveDownloadSnapshots(packages);

        // assert
        Assert.HasCount(2, result.GetValue().Succeeded);
        CollectionAssert.AreEqual(new[] { "Moved.Package" }, client.PackageRequests);
    }

    [TestMethod]
    public async Task RetrieveDownloadSnapshots_WithFailedOwnerQuery_ReportsEachPackageLookup()
    {
        // arrange
        TrackedPackageEntity[] packages = [Owned("A.One", "DarthPedro"), Owned("A.Two", "DarthPedro")];
        var client = new ErrorNuGetSearchClient();

        // act
        var result = await client.RetrieveDownloadSnapshots(packages);

        // assert
        var downloads = result.GetValue();
        Assert.IsTrue(downloads.AllFailed);
        Assert.HasCount(2, downloads.Failed);
        Assert.Contains("A.Two", downloads.Failed[1].Message);
    }

    private static TrackedPackageEntity Owned(string packageId, string owner) =>
        TrackedPackageEntity.Create(packageId, owner).GetValue();
}
