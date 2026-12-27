using Microsoft.EntityFrameworkCore.Migrations;
using System.Diagnostics.CodeAnalysis;

#nullable disable

namespace D20Tek.NuGet.Portfolio.Persistence.Migrations
{
    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public partial class SnapshotPerPackagePerDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // keep only the newest row per package and day, so the unique index can be created.
            migrationBuilder.Sql(
                """
                DELETE FROM PackageSnapshots
                WHERE Id NOT IN (SELECT MAX(Id) FROM PackageSnapshots GROUP BY TrackedPackageId, SnapshotDate);
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_PackageSnapshots_TrackedPackages_TrackedPackageId",
                table: "PackageSnapshots");

            migrationBuilder.DropIndex(
                name: "IX_PackageSnapshots_TrackedPackageId",
                table: "PackageSnapshots");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSnapshot_TrackedPackageId_SnapshotDate",
                table: "PackageSnapshots",
                columns: new[] { "TrackedPackageId", "SnapshotDate" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PackageSnapshots_TrackedPackages_TrackedPackageId",
                table: "PackageSnapshots",
                column: "TrackedPackageId",
                principalTable: "TrackedPackages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PackageSnapshots_TrackedPackages_TrackedPackageId",
                table: "PackageSnapshots");

            migrationBuilder.DropIndex(
                name: "IX_PackageSnapshot_TrackedPackageId_SnapshotDate",
                table: "PackageSnapshots");

            migrationBuilder.CreateIndex(
                name: "IX_PackageSnapshots_TrackedPackageId",
                table: "PackageSnapshots",
                column: "TrackedPackageId");

            migrationBuilder.AddForeignKey(
                name: "FK_PackageSnapshots_TrackedPackages_TrackedPackageId",
                table: "PackageSnapshots",
                column: "TrackedPackageId",
                principalTable: "TrackedPackages",
                principalColumn: "Id");
        }
    }
}
