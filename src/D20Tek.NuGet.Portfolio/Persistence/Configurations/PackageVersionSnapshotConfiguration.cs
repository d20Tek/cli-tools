using D20Tek.NuGet.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace D20Tek.NuGet.Portfolio.Persistence.Configurations;

internal sealed class PackageVersionSnapshotConfiguration : IEntityTypeConfiguration<PackageVersionSnapshotEntity>
{
    public void Configure(EntityTypeBuilder<PackageVersionSnapshotEntity> builder)
    {
        builder.ToTable("PackageVersionSnapshots");

        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedOnAdd();

        builder.Property(v => v.Version)
               .IsRequired()
               .HasMaxLength(PackageVersionSnapshotEntity.VersionMaxLength)
               .UseCollation("NOCASE");

        builder.Property(v => v.SnapshotDate).IsRequired();

        builder.Property(v => v.Downloads).IsRequired();

        builder.HasOne(v => v.TrackedPackage)
               .WithMany()
               .HasForeignKey(v => v.TrackedPackageId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(v => new { v.TrackedPackageId, v.Version, v.SnapshotDate })
               .IsUnique()
               .HasDatabaseName("IX_PackageVersionSnapshot_TrackedPackageId_Version_SnapshotDate");
    }
}
