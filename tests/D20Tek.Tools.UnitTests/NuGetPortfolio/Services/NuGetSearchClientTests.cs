using D20Tek.NuGet.Portfolio.Services;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Services;

[TestClass]
public partial class NuGetSearchClientTests
{
    private const string SearchUrl = "https://search.test/query";
    private const string SecondaryUrl = "https://secondary.test/query";
    private const string PrimaryDiag = "https://search.test/search/diag";
    private const string SecondaryDiag = "https://secondary.test/search/diag";

    [TestMethod]
    public async Task GetPackageAsync_WithPackageId_ReturnsTotalOwnersAndVersions()
    {
        // arrange
        var package = Package("create-guid", 600, ["DarthPedro"], ("1.0.0", 450), ("1.1.0", 150));
        var handler = CreateHandler(SearchPage(1, package));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("create-guid");

        // assert
        var downloads = result.GetValue();
        Assert.AreEqual("create-guid", downloads.PackageId);
        Assert.AreEqual(600, downloads.Total);
        CollectionAssert.AreEqual(new[] { "DarthPedro" }, downloads.Owners);
        Assert.HasCount(2, downloads.Versions);
        Assert.AreEqual("1.1.0", downloads.Versions[1].Version);
        Assert.AreEqual(150, downloads.Versions[1].Downloads);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithMoreThanTwentyVersions_ReturnsTotalDownloads()
    {
        // arrange
        var versions = Enumerable.Range(1, 26).Select(i => ($"1.0.{i}", (long)i * 10)).ToArray();
        var handler = CreateHandler(SearchPage(1, Package("d20tek-dicenotation", 3510, ["DarthPedro"], versions)));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("d20tek-dicenotation");

        // assert
        var package = result.GetValue();
        Assert.AreEqual(3510, package.Total);
        Assert.HasCount(26, package.Versions);
        Assert.AreEqual(package.Total, package.Versions.Sum(v => v.Downloads));
    }

    [TestMethod]
    public async Task GetPackageAsync_WithDifferentCase_ReturnsPackage()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Create-Guid", 600, ["DarthPedro"])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("create-guid");

        // assert
        Assert.AreEqual("Create-Guid", result.GetValue().PackageId);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithNoResults_ReturnsNotFound()
    {
        // arrange
        var handler = CreateHandler(SearchPage(0));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Missing.Package");

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NuGet.Package.NotFound", result.GetErrors()[0].Code);
        Assert.Contains("'Missing.Package' was not found on nuget.org", result.GetErrors()[0].Message);
        Assert.Contains("(it may be unlisted)", result.GetErrors()[0].Message);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithOnlyOtherPackageIds_ReturnsNotFound()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Other.Package", 10, [])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.AreEqual("NuGet.Package.NotFound", result.GetErrors()[0].Code);
    }

    [TestMethod]
    public async Task GetPackageAsync_CalledTwice_ReadsServiceIndexOnceAndSendsSearchQuery()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Test.Package", 10, [])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        await client.GetPackageAsync("Test.Package");
        await client.GetPackageAsync("Test.Package");

        // assert
        Assert.HasCount(1, handler.Requests.Where(r => r.ToString() == NuGetSearchClient.ServiceIndexUrl));
        var query = handler.Requests.Last().ToString();
        Assert.StartsWith($"{SearchUrl}?q=packageid%3ATest.Package&skip=0&take=1000", query);
        Assert.Contains("prerelease=true", query);
        Assert.Contains("semVerLevel=2.0.0", query);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithOwnersAsStringOrMissing_ReturnsOwners()
    {
        // arrange
        var handler = CreateHandler(
            """{ "totalHits": 1, "data": [ { "id": "One", "owners": "DarthPedro", "totalDownloads": 5 } ] }""",
            """{ "totalHits": 1, "data": [ { "id": "Two", "totalDownloads": 7 } ] }""");
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var first = await client.GetPackageAsync("One");
        var second = await client.GetPackageAsync("Two");

        // assert
        CollectionAssert.AreEqual(new[] { "DarthPedro" }, first.GetValue().Owners);
        Assert.IsEmpty(second.GetValue().Owners);
        Assert.IsEmpty(second.GetValue().Versions);
    }

    [TestMethod]
    public async Task GetByOwnerAsync_WithOwner_ReturnsAllPackages()
    {
        // arrange
        var handler = CreateHandler(
            SearchPage(2, Package("One", 10, ["DarthPedro"]), Package("Two", 20, ["DarthPedro"])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetByOwnerAsync("DarthPedro");

        // assert
        CollectionAssert.AreEqual(new[] { "One", "Two" }, result.GetValue().Select(p => p.PackageId).ToArray());
        Assert.StartsWith($"{SearchUrl}?q=owner%3ADarthPedro&skip=0", handler.Requests.Last().ToString());
    }

    [TestMethod]
    public async Task GetByOwnerAsync_WithMorePackagesThanOnePage_ReadsEveryPage()
    {
        // arrange
        var handler = CreateHandler(
            SearchPage(3, Package("One", 10, []), Package("Two", 20, [])),
            SearchPage(3, Package("Three", 30, [])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetByOwnerAsync("DarthPedro");

        // assert
        Assert.HasCount(3, result.GetValue());
        var queries = handler.Requests.Select(r => r.ToString()).Where(r => r.Contains("?q=")).ToArray();
        Assert.HasCount(2, queries);
        Assert.Contains("skip=0&", queries[0]);
        Assert.Contains("skip=2&", queries[1]);
    }

    [TestMethod]
    public async Task GetByOwnerAsync_WithNoPackages_ReturnsEmpty()
    {
        // arrange
        var handler = CreateHandler(SearchPage(0));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetByOwnerAsync("NoSuchOwner");

        // assert
        Assert.IsTrue(result.IsSuccess);
        Assert.IsEmpty(result.GetValue());
    }

    [TestMethod]
    public async Task GetPackageAsync_WithSecondaryRegionFresher_QueriesSecondary()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Primary", 10, [])))
            .On(PrimaryDiag, Diagnostics("2026-12-30T13:57:16+00:00"))
            .On(SecondaryDiag, Diagnostics("2027-01-01T16:31:56+00:00"))
            .On(SecondaryUrl, SearchPage(1, Package("Test.Package", 20, [])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.AreEqual(20, result.GetValue().Total);
        Assert.StartsWith($"{SecondaryUrl}?q=", handler.Requests.Last().ToString());
        Assert.AreEqual(DateTimeOffset.Parse("2027-01-01T16:31:56+00:00"), await client.GetDownloadsUpdatedAsync());
    }

    [TestMethod]
    public async Task GetPackageAsync_WithPrimaryRegionFresher_QueriesPrimary()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Test.Package", 10, [])))
            .On(PrimaryDiag, Diagnostics("2027-01-01T18:00:00+00:00"))
            .On(SecondaryDiag, Diagnostics("2027-01-01T16:31:56+00:00"));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.AreEqual(10, result.GetValue().Total);
        Assert.AreEqual(DateTimeOffset.Parse("2027-01-01T18:00:00+00:00"), await client.GetDownloadsUpdatedAsync());
    }

    [TestMethod]
    [DataRow("null", DisplayName = "Null response")]
    [DataRow("{}", DisplayName = "No auxiliary files")]
    [DataRow("""{ "AuxiliaryFiles": {} }""", DisplayName = "No downloads file")]
    [DataRow("""{ "AuxiliaryFiles": { "Downloads": {} } }""", DisplayName = "No last modified")]
    [DataRow("not json", DisplayName = "Not JSON")]
    public async Task GetDownloadsUpdatedAsync_WithUnreadableDiagnostics_UsesOtherRegion(string primaryDiag)
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Primary", 10, [])))
            .On(PrimaryDiag, primaryDiag)
            .On(SecondaryDiag, Diagnostics("2027-01-01T16:31:56+00:00"))
            .On(SecondaryUrl, SearchPage(1, Package("Test.Package", 20, [])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var updated = await client.GetDownloadsUpdatedAsync();

        // assert
        Assert.AreEqual(DateTimeOffset.Parse("2027-01-01T16:31:56+00:00"), updated);
        Assert.AreEqual(20, (await client.GetPackageAsync("Test.Package")).GetValue().Total);
    }

    [TestMethod]
    public async Task GetDownloadsUpdatedAsync_WithHangingRegion_GivesUpOnItAndUsesOther()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Primary", 10, [])))
            .On(PrimaryDiag, Diagnostics("2027-01-01T18:00:00+00:00"))
            .Slow(PrimaryDiag, TimeSpan.FromMinutes(5))
            .On(SecondaryDiag, Diagnostics("2027-01-01T16:31:56+00:00"))
            .On(SecondaryUrl, SearchPage(1, Package("Test.Package", 20, [])));
        var client = new NuGetSearchClient(new HttpClient(handler))
        {
            DiagnosticsTimeout = TimeSpan.FromMilliseconds(50)
        };
        var watch = System.Diagnostics.Stopwatch.StartNew();

        // act
        var updated = await client.GetDownloadsUpdatedAsync();

        // assert
        Assert.IsLessThan(TimeSpan.FromSeconds(30), watch.Elapsed);
        Assert.AreEqual(DateTimeOffset.Parse("2027-01-01T16:31:56+00:00"), updated);
        Assert.AreEqual(20, (await client.GetPackageAsync("Test.Package")).GetValue().Total);
    }

    [TestMethod]
    public async Task GetDownloadsUpdatedAsync_WithTwoRegions_ChecksThemInParallel()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Test.Package", 10, [])))
            .On(PrimaryDiag, Diagnostics("2027-01-01T18:00:00+00:00"))
            .On(SecondaryDiag, Diagnostics("2027-01-01T16:31:56+00:00"))
            .Slow("/search/diag", TimeSpan.FromMilliseconds(200));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var updated = await client.GetDownloadsUpdatedAsync();

        // assert
        Assert.AreEqual(2, handler.MaxSlowInFlight);
        Assert.AreEqual(DateTimeOffset.Parse("2027-01-01T18:00:00+00:00"), updated);
    }

    [TestMethod]
    public void DiagnosticsTimeout_ByDefault_IsTenSeconds()
    {
        // arrange
        var client = new NuGetSearchClient(new HttpClient(new RoutingHttpMessageHandler()));

        // act
        var timeout = client.DiagnosticsTimeout;

        // assert
        Assert.AreEqual(TimeSpan.FromSeconds(10), timeout);
    }

    [TestMethod]
    public async Task GetDownloadsUpdatedAsync_WithNoDiagnostics_UsesPrimaryAndReturnsNull()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Test.Package", 10, [])));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var updated = await client.GetDownloadsUpdatedAsync();

        // assert
        Assert.IsNull(updated);
        Assert.AreEqual(10, (await client.GetPackageAsync("Test.Package")).GetValue().Total);
        Assert.StartsWith($"{SearchUrl}?q=", handler.Requests.Last().ToString());
    }

    [TestMethod]
    public async Task GetDownloadsUpdatedAsync_WithQueries_ReadsEachRegionOnce()
    {
        // arrange
        var handler = CreateHandler(SearchPage(1, Package("Test.Package", 10, [])))
            .On(PrimaryDiag, Diagnostics("2027-01-01T18:00:00+00:00"));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        await client.GetDownloadsUpdatedAsync();
        await client.GetPackageAsync("Test.Package");
        await client.GetByOwnerAsync("DarthPedro");

        // assert
        Assert.HasCount(1, handler.Requests.Where(r => r.ToString() == PrimaryDiag));
        Assert.HasCount(1, handler.Requests.Where(r => r.ToString() == SecondaryDiag));
        Assert.HasCount(1, handler.Requests.Where(r => r.ToString() == NuGetSearchClient.ServiceIndexUrl));
    }

    [TestMethod]
    public async Task GetDownloadsUpdatedAsync_WithServiceIndexFailure_ReturnsNull()
    {
        // arrange
        var client = new NuGetSearchClient(new HttpClient(new RoutingHttpMessageHandler()));

        // act
        var updated = await client.GetDownloadsUpdatedAsync();

        // assert
        Assert.IsNull(updated);
    }

    private static string Diagnostics(string lastModified) =>
        $$"""
        {
          "Success": true,
          "AuxiliaryFiles": {
            "Loaded": "2027-01-01T18:05:08+00:00",
            "Downloads": { "LastModified": "{{lastModified}}", "FileSize": 320765996 }
          }
        }
        """;

    private static RoutingHttpMessageHandler CreateHandler(params string[] searchResponses) =>
        new RoutingHttpMessageHandler().On(NuGetSearchClient.ServiceIndexUrl, ServiceIndex(SearchUrl))
                                       .On(SearchUrl, searchResponses);

    private static string ServiceIndex(string searchUrl) =>
        $$"""
        {
          "version": "3.0.0",
          "resources": [
            { "@id": "https://api.test/registration/", "@type": "RegistrationsBaseUrl" },
            { "@id": "{{searchUrl}}", "@type": "SearchQueryService" },
            { "@id": "{{SecondaryUrl}}", "@type": "SearchQueryService" }
          ]
        }
        """;

    private static string SearchPage(int totalHits, params string[] packages) =>
        $$"""{ "totalHits": {{totalHits}}, "data": [ {{string.Join(", ", packages)}} ] }""";

    private static string Package(
        string id,
        long total,
        string[] owners,
        params (string Version, long Downloads)[] versions) =>
        $$"""
        {
          "id": "{{id}}",
          "owners": [ {{string.Join(", ", owners.Select(o => $"\"{o}\""))}} ],
          "totalDownloads": {{total}},
          "versions": [ {{string.Join(", ", versions.Select(Version))}} ]
        }
        """;

    private static string Version((string Version, long Downloads) v) =>
        $$"""{ "version": "{{v.Version}}", "downloads": {{v.Downloads}} }""";
}
