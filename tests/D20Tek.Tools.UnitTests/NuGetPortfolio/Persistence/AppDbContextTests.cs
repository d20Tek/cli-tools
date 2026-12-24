using D20Tek.NuGet.Portfolio.Domain;
using D20Tek.NuGet.Portfolio.Persistence;
using D20Tek.Tools.UnitTests.NuGetPortfolio.Fakes;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace D20Tek.Tools.UnitTests.NuGetPortfolio.Persistence;

[TestClass]
public class AppDbContextTests
{
    private const string MigrationBeforeUniqueSnapshots = "20250711235815_AddPackageSnapshotDateIndex";
    private const string MigrationBeforePlaylists = "20261223225906_SnapshotPerPackagePerDay";
    private const string MigrationBeforeVersionSnapshots = "20261224003101_AddTrackedPackageOwner";

    [TestMethod]
    public void ApplyMigrations_WithTempDatabaseFile_ShouldRunMigrations()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);

        // act
        dbContext.ApplyMigrations();

        // assert
        Assert.IsFalse(dbContext.Database.GetPendingMigrations().Any());
        Assert.AreEqual("Default", dbContext.Collections.Single().Name);
    }

    [TestMethod]
    public void ApplyMigrations_WithMemoryDb_ShouldThrowException()
    {
        // arrange
        var dbContext = InMemoryDbContext.Create();

        // act - assert
        Assert.Throws<SqliteException>(dbContext.ApplyMigrations);
    }

    [TestMethod]
    public void ApplyMigrations_WithDuplicateSnapshots_ShouldKeepNewestRowPerPackageAndDay()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);
        dbContext.GetService<IMigrator>().Migrate(MigrationBeforeUniqueSnapshots);
        dbContext.Database.ExecuteSqlRaw(
            """
            INSERT INTO Collections (Id, Name) VALUES (1, 'Default');
            INSERT INTO TrackedPackages (Id, PackageId, DateAdded, CollectionId) VALUES
                (1, 'Test.Package.1', '2026-12-01', 1),
                (2, 'Test.Package.2', '2026-12-01', 1);
            INSERT INTO PackageSnapshots (Id, SnapshotDate, Downloads, TrackedPackageId) VALUES
                (1, '2026-12-22', 10, 1),
                (2, '2026-12-22', 11, 1),
                (3, '2026-12-22', 20, 2),
                (4, '2026-12-21', 9, 1);
            """);

        // act
        dbContext.ApplyMigrations();

        // assert
        var snapshots = dbContext.PackageSnapshots.OrderBy(s => s.Id).ToArray();
        Assert.HasCount(3, snapshots);
        CollectionAssert.AreEqual(new[] { 2, 3, 4 }, snapshots.Select(s => s.Id).ToArray());
        Assert.AreEqual(11, snapshots[0].Downloads);
    }

    [TestMethod]
    public void ApplyMigrations_ThenAddDuplicateSnapshot_ShouldThrowException()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);
        dbContext.ApplyMigrations();
        var pkg = TestPackage.Create("Test.Package.1", 1);
        dbContext.TrackedPackages.Add(pkg);
        dbContext.PackageSnapshots.Add(PackageSnapshotEntity.Create(10, pkg, new DateOnly(2026, 12, 22)));
        dbContext.SaveChanges();

        // act
        dbContext.PackageSnapshots.Add(PackageSnapshotEntity.Create(11, pkg, new DateOnly(2026, 12, 22)));

        // assert
        Assert.ThrowsExactly<DbUpdateException>([ExcludeFromCodeCoverage] () => dbContext.SaveChanges());
    }

    [TestMethod]
    public void ApplyMigrations_ThenDeletePackageWithSnapshots_ShouldDeleteSnapshots()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);
        dbContext.ApplyMigrations();
        var pkg = TestPackage.Create("Test.Package.1", 1);
        dbContext.TrackedPackages.Add(pkg);
        dbContext.PackageSnapshots.Add(PackageSnapshotEntity.Create(10, pkg, new DateOnly(2026, 12, 22)));
        dbContext.SaveChanges();
        dbContext.ChangeTracker.Clear();

        // act
        var deleted = dbContext.TrackedPackages.Where(p => p.Id == pkg.Id).ExecuteDelete();

        // assert
        Assert.AreEqual(1, deleted);
        Assert.AreEqual(0, dbContext.PackageSnapshots.Count());
        Assert.AreEqual(0, dbContext.CollectionPackages.Count());
    }

    [TestMethod]
    public void ApplyMigrations_WithCollectionPerPackageAndDuplicates_ShouldMoveLinksAndMergePackages()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);
        dbContext.GetService<IMigrator>().Migrate(MigrationBeforePlaylists);
        dbContext.Database.ExecuteSqlRaw(
            """
            INSERT INTO Collections (Id, Name) VALUES (1, 'Default'), (2, 'Blazor');
            INSERT INTO TrackedPackages (Id, PackageId, DateAdded, CollectionId) VALUES
                (1, 'Test.Package.1', '2026-12-01', 1),
                (2, 'test.package.1', '2026-12-02', 2),
                (3, 'Test.Package.2', '2026-12-01', 1),
                (4, 'TEST.PACKAGE.1', '2026-12-03', 1);
            INSERT INTO PackageSnapshots (Id, SnapshotDate, Downloads, TrackedPackageId) VALUES
                (1, '2026-12-21', 10, 1),
                (2, '2026-12-21', 11, 2),
                (3, '2026-12-22', 12, 2),
                (4, '2026-12-21', 30, 3);
            """);

        // act
        dbContext.ApplyMigrations();

        // assert
        var packages = dbContext.TrackedPackages.OrderBy(p => p.Id).ToArray();
        CollectionAssert.AreEqual(new[] { 1, 3 }, packages.Select(p => p.Id).ToArray());
        Assert.AreEqual("Test.Package.1", packages[0].PackageId);

        var links = dbContext.CollectionPackages.OrderBy(l => l.TrackedPackageId).ThenBy(l => l.CollectionId)
                             .Select(l => $"{l.CollectionId}:{l.TrackedPackageId}").ToArray();
        CollectionAssert.AreEqual(new[] { "1:1", "2:1", "1:3" }, links);

        var snapshots = dbContext.PackageSnapshots.OrderBy(s => s.TrackedPackageId).ThenBy(s => s.SnapshotDate)
                                 .Select(s => $"{s.TrackedPackageId}:{s.SnapshotDate:MM-dd}:{s.Downloads}").ToArray();
        CollectionAssert.AreEqual(new[] { "1:12-21:11", "1:12-22:12", "3:12-21:30" }, snapshots);
    }

    [TestMethod]
    public void ApplyMigrations_ThenAddPackageIdInOtherCase_ShouldThrowException()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);
        dbContext.ApplyMigrations();
        dbContext.TrackedPackages.Add(TestPackage.Create("Test.Package.1"));
        dbContext.SaveChanges();

        // act
        dbContext.TrackedPackages.Add(TestPackage.Create("TEST.PACKAGE.1"));

        // assert
        Assert.ThrowsExactly<DbUpdateException>([ExcludeFromCodeCoverage] () => dbContext.SaveChanges());
    }

    [TestMethod]
    public void ApplyMigrations_FromOwnerMigration_ShouldAddVersionAndRunTables()
    {
        // arrange
        using var file = new TempDatabaseFile();
        using var dbContext = new AppContextFactory(file.ConnectionString).CreateDbContext([]);
        dbContext.GetService<IMigrator>().Migrate(MigrationBeforeVersionSnapshots);
        dbContext.Database.ExecuteSqlRaw(
            """
            INSERT INTO Collections (Id, Name) VALUES (1, 'Default');
            INSERT INTO TrackedPackages (Id, PackageId, Owner, DateAdded)
                VALUES (1, 'Test.Package.1', 'DarthPedro', '2026-12-01');
            INSERT INTO PackageSnapshots (Id, SnapshotDate, Downloads, TrackedPackageId)
                VALUES (1, '2026-12-21', 10, 1);
            """);

        // act
        dbContext.ApplyMigrations();

        // assert
        var pkg = dbContext.TrackedPackages.Single();
        Assert.AreEqual(1, dbContext.PackageSnapshots.Count());
        dbContext.SnapshotRuns.Add(SnapshotRunEntity.Create(DateTime.Now, "all", 1, 0, 1, []));
        dbContext.PackageVersionSnapshots.Add(
            PackageVersionSnapshotEntity.Create(pkg, "1.0.0", new DateOnly(2026, 12, 22), 4));
        dbContext.SaveChanges();
        dbContext.PackageVersionSnapshots.Add(
            PackageVersionSnapshotEntity.Create(pkg, "1.0.0", new DateOnly(2026, 12, 22), 5));
        Assert.ThrowsExactly<DbUpdateException>([ExcludeFromCodeCoverage] () => dbContext.SaveChanges());
    }
}
