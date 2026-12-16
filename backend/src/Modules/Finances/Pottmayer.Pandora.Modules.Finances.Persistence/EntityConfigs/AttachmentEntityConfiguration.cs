using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.EntityConfigs;

internal sealed class AttachmentEntityConfiguration : IEntityTypeConfiguration<Attachment>
{
    public void Configure(EntityTypeBuilder<Attachment> builder)
    {
        builder.ToTable("fin017_attachment", FinancesModule.Schema);

        builder.HasKey(a => a.Id).HasName("pk_fin017");

        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(a => a.TransactionId).HasColumnName("transaction_id");
        builder.Property(a => a.PendingTransactionId).HasColumnName("pending_transaction_id");
        builder.Property(a => a.CardStatementId).HasColumnName("card_statement_id");
        builder.Property(a => a.Kind)
               .HasColumnName("kind")
               .HasMaxLength(20)
               .HasConversion(k => k.Value, v => AttachmentKind.FromValue(v))
               .IsRequired();
        builder.Property(a => a.LibraryFileId).HasColumnName("library_file_id").IsRequired();
        builder.Property(a => a.Note).HasColumnName("note").HasMaxLength(500);
        builder.Property(a => a.CreatedAt).HasColumnName("created_at").IsRequired();

        // Declared so EF inserts a new transaction or suggestion before the attachment that points at it
        // (approving moves the attachment onto the transaction created in the same unit of work).
        builder.HasOne<Transaction>().WithMany().HasForeignKey(a => a.TransactionId).HasConstraintName("fk_fin017_transaction_id");
        builder.HasOne<PendingTransaction>().WithMany().HasForeignKey(a => a.PendingTransactionId).HasConstraintName("fk_fin017_pending_transaction_id");

        builder.HasIndex(a => a.TransactionId).HasDatabaseName("ix_fin017_transaction_id");
        builder.HasIndex(a => a.PendingTransactionId).HasDatabaseName("ix_fin017_pending_transaction_id");
        builder.HasIndex(a => a.CardStatementId).HasDatabaseName("ix_fin017_card_statement_id");
        builder.HasIndex(a => a.LibraryFileId).HasDatabaseName("ix_fin017_library_file_id");
    }
}
