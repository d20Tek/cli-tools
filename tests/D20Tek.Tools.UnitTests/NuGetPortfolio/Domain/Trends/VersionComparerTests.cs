using D20Tek.NuGet.Portfolio.Domain.Trends;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Domain.Trends;

[TestClass]
public class VersionComparerTests
{
    [TestMethod]
    [DataRow("2.0.0", "10.0.0", DisplayName = "Numbers by value")]
    [DataRow("1.0", "1.0.1", DisplayName = "Missing part is zero")]
    [DataRow("1.0.0-beta", "1.0.0", DisplayName = "Prerelease before release")]
    [DataRow("1.0.0-alpha", "1.0.0-beta", DisplayName = "Labels as text")]
    [DataRow("1.0.0-BETA", "1.0.0-gamma", DisplayName = "Labels ignore case")]
    [DataRow("1.0.0-beta.2", "1.0.0-beta.10", DisplayName = "Label numbers by value")]
    [DataRow("1.0.0-beta.9", "1.0.0-beta.x", DisplayName = "Label number before text")]
    [DataRow("1.0.0-beta", "1.0.0-beta.1", DisplayName = "Shorter label first")]
    [DataRow("1.0.x", "1.0.y", DisplayName = "Non-numeric parts as text")]
    public void Compare_WithLowerFirst_OrdersBothWays(string lower, string higher)
    {
        // arrange
        var comparer = VersionComparer.Instance;

        // act
        var forward = comparer.Compare(lower, higher);
        var backward = comparer.Compare(higher, lower);

        // assert
        Assert.IsLessThan(0, forward);
        Assert.IsGreaterThan(0, backward);
    }

    [TestMethod]
    [DataRow("1.0.0", "1.0", DisplayName = "Trailing zero")]
    [DataRow("1.0.0+build.1", "1.0.0+build.2", DisplayName = "Build metadata ignored")]
    [DataRow("1.0.0-Beta.1", "1.0.0-beta.1", DisplayName = "Label case ignored")]
    [DataRow(null, null, DisplayName = "Both null")]
    public void Compare_WithEquivalentVersions_ReturnsZero(string? x, string? y)
    {
        // arrange
        var comparer = VersionComparer.Instance;

        // act
        var result = comparer.Compare(x, y);

        // assert
        Assert.AreEqual(0, result);
    }

    [TestMethod]
    public void Compare_WhenSorting_OrdersNewestLast()
    {
        // arrange
        string[] versions = ["1.10.0", "1.2.0", "1.2.0-rc.1", "0.9.15", "1.2.0-beta"];

        // act
        var sorted = versions.Order(VersionComparer.Instance).ToArray();

        // assert
        CollectionAssert.AreEqual(new[] { "0.9.15", "1.2.0-beta", "1.2.0-rc.1", "1.2.0", "1.10.0" }, sorted);
    }
}
