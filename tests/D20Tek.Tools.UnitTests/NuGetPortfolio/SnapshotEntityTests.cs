using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio;

[TestClass]
public class SnapshotEntityTests
{
    [TestMethod]
    public void PackageVersionSnapshotEntity_Creation_ShouldSetAllProperties()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1");

        // act
        var result = PackageVersionSnapshotEntity.Create(pkg, "1.2.3", new DateOnly(2026, 12, 22), 42);

        // assert
        Assert.AreEqual(0, result.Id);
        Assert.AreEqual(0, result.TrackedPackageId);
        Assert.AreEqual("1.2.3", result.Version);
        Assert.AreEqual(new DateOnly(2026, 12, 22), result.SnapshotDate);
        Assert.AreEqual(42, result.Downloads);
    }

    [TestMethod]
    public void PackageVersionSnapshotEntity_ChangeDownloads_ShouldUpdateDownloads()
    {
        // arrange
        var pkg = TestPackage.Create("Pkg");
        var result = PackageVersionSnapshotEntity.Create(pkg, "1.0.0", new DateOnly(2026, 12, 22), 1);

        // act
        result.ChangeDownloads(0);

        // assert
        Assert.AreEqual(0, result.Downloads);
    }

    [TestMethod]
    public void PackageVersionSnapshotEntity_WithNegativeDownloads_ShouldThrow()
    {
        // arrange
        var pkg = TestPackage.Create("Pkg");
        var result = PackageVersionSnapshotEntity.Create(pkg, "1.0.0", new DateOnly(2026, 12, 22), 1);

        // act - assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>([ExcludeFromCodeCoverage] () => result.ChangeDownloads(-1));
    }

    [TestMethod]
    public void SnapshotRunEntity_Creation_ShouldSetAllPropertiesAndJoinErrors()
    {
        // arrange
        var startedAt = new DateTime(2026, 12, 22, 12, 10, 0);

        // act
        var result = SnapshotRunEntity.Create(startedAt, "all", 50, 2, 7, ["First error.", "Second error."]);

        // assert
        Assert.AreEqual(startedAt, result.StartedAt);
        Assert.AreEqual("all", result.Scope);
        Assert.AreEqual(50, result.Saved);
        Assert.AreEqual(2, result.Failed);
        Assert.AreEqual(7, result.VersionsChanged);
        Assert.AreEqual($"First error.{Environment.NewLine}Second error.", result.Errors);
        Assert.IsNull(result.DataAsOf);
        Assert.IsFalse(result.IsStale);
    }

    [TestMethod]
    public void SnapshotRunEntity_CreationWithDataAsOf_ShouldSetFreshness()
    {
        // arrange
        var dataAsOf = new DateTime(2026, 12, 30, 5, 57, 0);

        // act
        var result = SnapshotRunEntity.Create(DateTime.Now, "all", 53, 0, 0, [], dataAsOf, isStale: true);

        // assert
        Assert.AreEqual(dataAsOf, result.DataAsOf);
        Assert.IsTrue(result.IsStale);
    }

    [TestMethod]
    public void SnapshotRunEntity_CreationWithoutErrors_ShouldLeaveErrorsEmpty()
    {
        // arrange

        // act
        var result = SnapshotRunEntity.Create(DateTime.Now, "collection 1", 3, 0, 0, []);

        // assert
        Assert.IsNull(result.Errors);
    }
}
