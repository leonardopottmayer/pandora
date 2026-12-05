using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.EntityConfigs;

internal sealed class ApiKeyEntityConfiguration : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.ToTable("idt010_api_key", IdentityModule.Schema);

        builder.HasKey(k => k.Id)
               .HasName("pk_idt010");

        builder.Property(k => k.Id)
               .HasColumnName("id")
               .ValueGeneratedNever();

        builder.Property(k => k.UserId)
               .HasColumnName("user_id")
               .IsRequired();

        builder.Property(k => k.Name)
               .HasColumnName("name")
               .HasMaxLength(ApiKey.NameMaxLength)
               .IsRequired();

        builder.Property(k => k.Kind)
               .HasColumnName("kind")
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(k => k.KeyHash)
               .HasColumnName("key_hash")
               .HasMaxLength(64)
               .IsRequired();

        builder.HasIndex(k => k.KeyHash)
               .HasDatabaseName("uq_idt010_key_hash")
               .IsUnique();

        builder.Property(k => k.KeyHint)
               .HasColumnName("key_hint")
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(k => k.Access)
               .HasColumnName("access")
               .HasMaxLength(10)
               .IsRequired();

        builder.Property(k => k.Permissions)
               .HasColumnName("permissions")
               .HasColumnType("text[]")
               .IsRequired();

        builder.Property(k => k.ExpiresAt)
               .HasColumnName("expires_at");

        builder.Property(k => k.LastUsedAt)
               .HasColumnName("last_used_at");

        builder.Property(k => k.RevokedAt)
               .HasColumnName("revoked_at");

        builder.Property(k => k.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.Property(k => k.UpdatedAt)
               .HasColumnName("updated_at")
               .IsRequired();

        builder.HasOne<User>()
               .WithMany()
               .HasForeignKey(k => k.UserId)
               .HasConstraintName("fk_idt010_user_id")
               .OnDelete(DeleteBehavior.Cascade);
    }
}
