using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.EntityConfigs;

internal sealed class PasskeyEntityConfiguration : IEntityTypeConfiguration<Passkey>
{
    public void Configure(EntityTypeBuilder<Passkey> builder)
    {
        builder.ToTable("idt012_passkey", IdentityModule.Schema);

        builder.HasKey(p => p.Id)
               .HasName("pk_idt012");

        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(p => p.CredentialId).HasColumnName("credential_id").IsRequired();
        builder.Property(p => p.PublicKey).HasColumnName("public_key").IsRequired();
        builder.Property(p => p.SignCount).HasColumnName("sign_count").IsRequired();
        builder.Property(p => p.Aaguid).HasColumnName("aaguid");
        builder.Property(p => p.Transports).HasColumnName("transports").HasMaxLength(100);
        builder.Property(p => p.BackupEligible).HasColumnName("backup_eligible").IsRequired();
        builder.Property(p => p.BackedUp).HasColumnName("backed_up").IsRequired();
        builder.Property(p => p.Name).HasColumnName("name").HasMaxLength(Passkey.NameMaxLength).IsRequired();
        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.LastUsedAt).HasColumnName("last_used_at");
        builder.Ignore(p => p.TransportList);

        builder.HasIndex(p => p.CredentialId)
               .HasDatabaseName("uq_idt012_credential_id")
               .IsUnique();

        builder.HasIndex(p => p.UserId)
               .HasDatabaseName("ix_idt012_user_id");

        builder.HasOne<User>()
               .WithMany()
               .HasForeignKey(p => p.UserId)
               .HasConstraintName("fk_idt012_user_id")
               .OnDelete(DeleteBehavior.Cascade);
    }
}
