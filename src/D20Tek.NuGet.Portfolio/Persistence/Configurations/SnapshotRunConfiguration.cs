using D20Tek.NuGet.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace D20Tek.NuGet.Portfolio.Persistence.Configurations;

internal sealed class SnapshotRunConfiguration : IEntityTypeConfiguration<SnapshotRunEntity>
{
    public void Configure(EntityTypeBuilder<SnapshotRunEntity> builder)
    {
        builder.ToTable("SnapshotRuns");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();

        builder.Property(r => r.StartedAt).IsRequired();

        builder.Property(r => r.Scope).IsRequired().HasMaxLength(SnapshotRunEntity.ScopeMaxLength);

        builder.HasIndex(r => r.StartedAt).HasDatabaseName("IX_SnapshotRun_StartedAt");
    }
}
