using D20Tek.NuGet.Portfolio.Services;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Services;

public partial class NuGetSearchClientTests
{
    [TestMethod]
    public async Task GetPackageAsync_WithHttpFailure_ReturnsErrorNamingPackage()
    {
        // arrange
        var handler = new RoutingHttpMessageHandler().On(NuGetSearchClient.ServiceIndexUrl, ServiceIndex(SearchUrl));
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NuGet.Search.Failed", result.GetErrors()[0].Code);
        Assert.StartsWith("Could not get downloads for package 'Test.Package':", result.GetErrors()[0].Message);
    }

    [TestMethod]
    public async Task GetByOwnerAsync_WithHttpFailure_ReturnsErrorNamingOwner()
    {
        // arrange
        var client = new NuGetSearchClient(new HttpClient(new RoutingHttpMessageHandler()));

        // act
        var result = await client.GetByOwnerAsync("DarthPedro");

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.StartsWith("Could not get downloads for owner 'DarthPedro':", result.GetErrors()[0].Message);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithServiceIndexMissingSearch_ReturnsError()
    {
        // arrange
        var handler = new RoutingHttpMessageHandler()
            .On(NuGetSearchClient.ServiceIndexUrl, """{ "version": "3.0.0", "resources": [] }""");
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.Contains("The NuGet service index has no SearchQueryService resource.", result.GetErrors()[0].Message);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithNullServiceIndex_ReturnsError()
    {
        // arrange
        var handler = new RoutingHttpMessageHandler().On(NuGetSearchClient.ServiceIndexUrl, "null");
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.Contains("The NuGet service index has no SearchQueryService resource.", result.GetErrors()[0].Message);
    }

    [TestMethod]
    public async Task GetPackageAsync_WithNullSearchResponse_ReturnsError()
    {
        // arrange
        var handler = CreateHandler("null");
        var client = new NuGetSearchClient(new HttpClient(handler));

        // act
        var result = await client.GetPackageAsync("Test.Package");

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.Contains("The search service returned an empty response.", result.GetErrors()[0].Message);
    }
}
