using D20Tek.NuGet.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace D20Tek.NuGet.Portfolio.Persistence.Configurations;

internal sealed class CollectionPackageConfiguration : IEntityTypeConfiguration<CollectionPackageEntity>
{
    public void Configure(EntityTypeBuilder<CollectionPackageEntity> builder)
    {
        builder.ToTable("CollectionPackages");

        builder.HasKey(cp => new { cp.CollectionId, cp.TrackedPackageId });

        builder.HasOne(cp => cp.Collection)
               .WithMany(c => c.Packages)
               .HasForeignKey(cp => cp.CollectionId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(cp => cp.TrackedPackage)
               .WithMany(tp => tp.Collections)
               .HasForeignKey(cp => cp.TrackedPackageId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
