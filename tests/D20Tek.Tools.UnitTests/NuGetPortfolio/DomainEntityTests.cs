using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio;

[TestClass]
public class DomainEntityTests
{
    [TestMethod]
    public void CollectionEntity_Creation_ShouldSetAllProperties()
    {
        // arrange

        // act
        var result = CollectionEntity.Create("TestCat");
        var coll = result.GetValue();

        // assert
        Assert.AreEqual(0, coll.Id);
        Assert.AreEqual("TestCat", coll.Name);
        Assert.IsEmpty(coll.Packages);
    }

    [TestMethod]
    public void TrackedPackageEntity_Creation_ShouldSetAllProperties()
    {
        // arrange

        // act
        var result = TrackedPackageEntity.Create("Test.Package.1");
        var tracked = result.GetValue();

        // assert
        Assert.AreEqual(0, tracked.Id);
        Assert.AreEqual("Test.Package.1", tracked.PackageId);
        Assert.IsEmpty(tracked.Collections);
        Assert.AreEqual(DateOnly.FromDateTime(DateTime.Now.ToLocalTime()), tracked.DateAdded);
    }

    [TestMethod]
    public void TrackedPackageEntity_SetOwner_ShouldTrimOrClearOwner()
    {
        // arrange
        var tracked = TrackedPackageEntity.Create("Test.Package.1", " DarthPedro ").GetValue();

        // act
        var trimmed = tracked.Owner;
        tracked.SetOwner("  ");

        // assert
        Assert.AreEqual("DarthPedro", trimmed);
        Assert.IsNull(tracked.Owner);
    }

    [TestMethod]
    public void TrackedPackageEntity_SetOwnerTooLong_ShouldReturnValidationError()
    {
        // arrange
        var tracked = TrackedPackageEntity.Create("Test.Package.1", "DarthPedro").GetValue();

        // act
        var result = tracked.SetOwner(new string('x', 65));

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("TrackedPackage.Owner.MaxLength", result.GetErrors()[0].Code);
        Assert.AreEqual("DarthPedro", tracked.Owner);
    }

    [TestMethod]
    public void TrackedPackageEntity_AddToCollections_ShouldAddLinks()
    {
        // arrange
        var tracked = TrackedPackageEntity.Create("Test.Package.1").GetValue();

        // act
        tracked.AddToCollection(1);
        var result = tracked.AddToCollection(2);

        // assert
        Assert.IsTrue(result.IsSuccess);
        CollectionAssert.AreEqual(new[] { 1, 2 }, tracked.Collections.Select(c => c.CollectionId).ToArray());
        Assert.AreSame(tracked, tracked.Collections[0].TrackedPackage);
        Assert.IsTrue(tracked.IsInCollection(2));
        Assert.IsFalse(tracked.IsInCollection(3));
    }

    [TestMethod]
    public void TrackedPackageEntity_AddToSameCollectionTwice_ShouldReturnConflict()
    {
        // arrange
        var tracked = TestPackage.Create("Test.Package.1", 1);

        // act
        var result = tracked.AddToCollection(1);

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("TrackedPackage.AlreadyInCollection", result.GetErrors()[0].Code);
        Assert.HasCount(1, tracked.Collections);
    }

    [TestMethod]
    public void TrackedPackageEntity_RemoveFromCollection_ShouldRemoveOnlyThatLink()
    {
        // arrange
        var tracked = TestPackage.Create("Test.Package.1", 1, 2);

        // act
        var result = tracked.RemoveFromCollection(1);

        // assert
        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(tracked.IsInCollection(1));
        Assert.IsTrue(tracked.IsInCollection(2));
    }

    [TestMethod]
    public void TrackedPackageEntity_RemoveFromCollectionNotIncluded_ShouldReturnNotFound()
    {
        // arrange
        var tracked = TestPackage.Create("Test.Package.1", 1);

        // act
        var result = tracked.RemoveFromCollection(2);

        // assert
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("TrackedPackage.NotInCollection", result.GetErrors()[0].Code);
    }

    [TestMethod]
    public void PackageSnapshotEntity_Creation_ShouldSetAllProperties()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);

        // act
        var result = PackageSnapshotEntity.Create(12, pkg);

        // assert
        Assert.AreEqual(0, result.Id);
        Assert.AreEqual(0, result.TrackedPackageId);
        Assert.AreEqual(12, result.Downloads);
        Assert.AreEqual(DateOnly.FromDateTime(DateTime.Now.ToLocalTime()), result.SnapshotDate);
    }

    [TestMethod]
    public void PackageSnapshotEntity_CreationWithDate_ShouldSetSnapshotDate()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);

        // act
        var result = PackageSnapshotEntity.Create(12, pkg, new DateOnly(2026, 12, 10));

        // assert
        Assert.AreEqual(new DateOnly(2026, 12, 10), result.SnapshotDate);
    }

    [TestMethod]
    public void PackageSnapshotEntity_CreationWithZeroDownloads_ShouldSucceed()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);

        // act
        var result = PackageSnapshotEntity.Create(0, pkg);

        // assert
        Assert.AreEqual(0, result.Downloads);
    }

    [TestMethod]
    public void PackageSnapshotEntity_CreationWithNegativeDownloads_ShouldThrow()
    {
        // arrange
        var pkg = TestPackage.Create("Test.Package.1", 1);

        // act - assert
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            [ExcludeFromCodeCoverage] () => PackageSnapshotEntity.Create(-1, pkg));
    }
}
