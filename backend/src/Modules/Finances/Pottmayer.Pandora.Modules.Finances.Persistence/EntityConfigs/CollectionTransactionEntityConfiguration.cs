using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.EntityConfigs;

internal sealed class CollectionTransactionEntityConfiguration : IEntityTypeConfiguration<CollectionTransaction>
{
    public void Configure(EntityTypeBuilder<CollectionTransaction> builder)
    {
        builder.ToTable("fin031_collection_transaction", FinancesModule.Schema);

        builder.HasKey(l => l.Id).HasName("pk_fin031");

        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(l => l.CollectionId).HasColumnName("collection_id").IsRequired();
        builder.Property(l => l.TransactionId).HasColumnName("transaction_id").IsRequired();

        builder.Property(l => l.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(l => l.CreatedBy).HasColumnName("created_by");
        builder.Property(l => l.UpdatedAt).HasColumnName("updated_at");
        builder.Property(l => l.UpdatedBy).HasColumnName("updated_by");

        // Modelled so that a transaction and its links, saved together, are inserted in the order the FKs need.
        builder.HasOne<Collection>().WithMany().HasForeignKey(l => l.CollectionId)
            .HasConstraintName("fk_fin031_collection_id").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(l => l.TransactionId)
            .HasConstraintName("fk_fin031_transaction_id").OnDelete(DeleteBehavior.Cascade);
    }
}
