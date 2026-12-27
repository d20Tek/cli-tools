using Microsoft.EntityFrameworkCore.Migrations;
using System.Diagnostics.CodeAnalysis;

#nullable disable

namespace D20Tek.NuGet.Portfolio.Persistence.Migrations
{
    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public partial class CollectionsAsPlaylists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CollectionPackages",
                columns: table => new
                {
                    CollectionId = table.Column<int>(type: "INTEGER", nullable: false),
                    TrackedPackageId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionPackages", x => new { x.CollectionId, x.TrackedPackageId });
                    table.ForeignKey(
                        name: "FK_CollectionPackages_Collections_CollectionId",
                        column: x => x.CollectionId,
                        principalTable: "Collections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CollectionPackages_TrackedPackages_TrackedPackageId",
                        column: x => x.TrackedPackageId,
                        principalTable: "TrackedPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // map every package to the oldest package with the same id (ignoring case), so duplicates merge.
            migrationBuilder.Sql(
                """
                CREATE TEMP TABLE PackageGroups AS
                    SELECT p.Id AS PackageId,
                           (SELECT MIN(k.Id) FROM TrackedPackages k
                            WHERE k.PackageId = p.PackageId COLLATE NOCASE) AS KeepId
                    FROM TrackedPackages p;
                """);

            // copy each package's collection into the link table, using the merged package.
            migrationBuilder.Sql(
                """
                INSERT OR IGNORE INTO CollectionPackages (CollectionId, TrackedPackageId)
                    SELECT p.CollectionId, g.KeepId
                    FROM TrackedPackages p JOIN PackageGroups g ON g.PackageId = p.Id;
                """);

            // keep the newest snapshot per merged package and day, then move snapshots onto the kept package.
            migrationBuilder.Sql(
                """
                DELETE FROM PackageSnapshots WHERE Id NOT IN (
                    SELECT MAX(s.Id) FROM PackageSnapshots s JOIN PackageGroups g ON g.PackageId = s.TrackedPackageId
                    GROUP BY g.KeepId, s.SnapshotDate);

                UPDATE PackageSnapshots
                SET TrackedPackageId =
                    (SELECT g.KeepId FROM PackageGroups g WHERE g.PackageId = PackageSnapshots.TrackedPackageId);

                DELETE FROM TrackedPackages WHERE Id NOT IN (SELECT KeepId FROM PackageGroups);

                DROP TABLE PackageGroups;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_TrackedPackages_Collections_CollectionId",
                table: "TrackedPackages");

            migrationBuilder.DropIndex(
                name: "IX_TrackedPackages_CollectionId",
                table: "TrackedPackages");

            migrationBuilder.DropColumn(
                name: "CollectionId",
                table: "TrackedPackages");

            migrationBuilder.AlterColumn<string>(
                name: "PackageId",
                table: "TrackedPackages",
                type: "TEXT",
                maxLength: 256,
                nullable: false,
                collation: "NOCASE",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 256);

            migrationBuilder.CreateIndex(
                name: "IX_TrackedPackage_PackageId",
                table: "TrackedPackages",
                column: "PackageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CollectionPackages_TrackedPackageId",
                table: "CollectionPackages",
                column: "TrackedPackageId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TrackedPackage_PackageId",
                table: "TrackedPackages");

            migrationBuilder.AlterColumn<string>(
                name: "PackageId",
                table: "TrackedPackages",
                type: "TEXT",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 256,
                oldCollation: "NOCASE");

            migrationBuilder.AddColumn<int>(
                name: "CollectionId",
                table: "TrackedPackages",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            // each package goes back to one collection: its first link, or the first collection if it has none.
            migrationBuilder.Sql(
                """
                UPDATE TrackedPackages
                SET CollectionId = COALESCE(
                    (SELECT MIN(cp.CollectionId) FROM CollectionPackages cp WHERE cp.TrackedPackageId = TrackedPackages.Id),
                    (SELECT MIN(c.Id) FROM Collections c));
                """);

            migrationBuilder.DropTable(
                name: "CollectionPackages");

            migrationBuilder.CreateIndex(
                name: "IX_TrackedPackages_CollectionId",
                table: "TrackedPackages",
                column: "CollectionId");

            migrationBuilder.AddForeignKey(
                name: "FK_TrackedPackages_Collections_CollectionId",
                table: "TrackedPackages",
                column: "CollectionId",
                principalTable: "Collections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
