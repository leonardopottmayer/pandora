using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Files.Persistence.EntityConfigs;

internal sealed class UploadLinkEntityConfiguration : IEntityTypeConfiguration<UploadLink>
{
    public void Configure(EntityTypeBuilder<UploadLink> builder)
    {
        builder.ToTable("fil013_upload_link", FilesModule.Schema);
        builder.HasKey(l => l.Id).HasName("pk_fil013");

        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(l => l.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(l => l.FolderId).HasColumnName("folder_id");
        builder.Property(l => l.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(l => l.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(l => l.UsedAt).HasColumnName("used_at");
        builder.Property(l => l.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(l => l.TokenHash).IsUnique().HasDatabaseName("uq_fil013_token_hash");
    }
}
