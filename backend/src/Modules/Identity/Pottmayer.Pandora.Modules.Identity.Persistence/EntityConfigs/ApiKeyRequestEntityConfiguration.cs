using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.EntityConfigs;

internal sealed class ApiKeyRequestEntityConfiguration : IEntityTypeConfiguration<ApiKeyRequest>
{
    public void Configure(EntityTypeBuilder<ApiKeyRequest> builder)
    {
        builder.ToTable("idt011_api_key_request", IdentityModule.Schema);

        builder.HasKey(r => r.Id)
               .HasName("pk_idt011");

        builder.Property(r => r.Id)
               .HasColumnName("id")
               .ValueGeneratedNever();

        builder.Property(r => r.ApiKeyId)
               .HasColumnName("api_key_id")
               .IsRequired();

        builder.Property(r => r.UserId)
               .HasColumnName("user_id")
               .IsRequired();

        builder.Property(r => r.Method)
               .HasColumnName("method")
               .HasMaxLength(10)
               .IsRequired();

        builder.Property(r => r.Operation)
               .HasColumnName("operation")
               .HasMaxLength(ApiKeyRequest.OperationMaxLength)
               .IsRequired();

        builder.Property(r => r.Status)
               .HasColumnName("status")
               .HasColumnType("smallint")
               .IsRequired();

        builder.Property(r => r.DurationMs)
               .HasColumnName("duration_ms")
               .IsRequired();

        builder.Property(r => r.Ip)
               .HasColumnName("ip")
               .HasMaxLength(45);

        builder.Property(r => r.UserAgent)
               .HasColumnName("user_agent")
               .HasMaxLength(ApiKeyRequest.UserAgentMaxLength);

        builder.Property(r => r.OccurredAt)
               .HasColumnName("occurred_at")
               .IsRequired();

        builder.HasIndex(r => new { r.ApiKeyId, r.OccurredAt })
               .HasDatabaseName("ix_idt011_api_key_id_occurred_at");

        builder.HasOne<ApiKey>()
               .WithMany()
               .HasForeignKey(r => r.ApiKeyId)
               .HasConstraintName("fk_idt011_api_key_id")
               .OnDelete(DeleteBehavior.Cascade);
    }
}
