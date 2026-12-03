using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ScrapGo.Core.Modules.QuickbaseEngine.Domain.Writes;

namespace ScrapGo.Core.Modules.QuickbaseEngine.Infrastructure.Persistence.Configurations;

public sealed class RecordWriteConfiguration : IEntityTypeConfiguration<RecordWrite>
{
    public void Configure(EntityTypeBuilder<RecordWrite> builder)
    {
        builder.ToTable("record_writes", table => table.HasCheckConstraint(
            "ck_record_writes_status", "status IN ('Pending', 'Completed')"));

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Scope).HasColumnType("text").IsRequired();
        builder.Property(w => w.IdempotencyKey).HasColumnType("text").IsRequired();
        builder.Property(w => w.Status).HasColumnType("text").HasConversion<string>().IsRequired();
        builder.Property(w => w.ResponseJson).HasColumnType("jsonb");
        builder.Property(w => w.CreatedAt).HasColumnType("timestamptz").IsRequired();
        builder.Property(w => w.CompletedAt).HasColumnType("timestamptz");

        // The claim's ON CONFLICT arbiter.
        builder.HasIndex(w => new { w.Scope, w.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName(IdempotencyStore.ScopeKeyConstraint);

        // For purging expired keys.
        builder.HasIndex(w => w.CreatedAt).HasDatabaseName("ix_record_writes_created_at");
    }
}
