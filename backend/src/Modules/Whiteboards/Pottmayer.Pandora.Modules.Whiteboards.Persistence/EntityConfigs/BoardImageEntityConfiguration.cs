using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class BoardImageEntityConfiguration : IEntityTypeConfiguration<BoardImage>
{
    public void Configure(EntityTypeBuilder<BoardImage> builder)
    {
        builder.ToTable("wbd003_image", WhiteboardsModule.Schema);

        builder.HasKey(i => i.Id).HasName("pk_wbd003");

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(i => i.BoardId).HasColumnName("board_id");
        builder.Property(i => i.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        builder.Property(i => i.ContentType).HasColumnName("content_type").HasMaxLength(255).IsRequired();
        builder.Property(i => i.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(i => i.Width).HasColumnName("width").IsRequired();
        builder.Property(i => i.Height).HasColumnName("height").IsRequired();
        builder.Property(i => i.StorageBackend).HasColumnName("storage_backend").HasMaxLength(50).IsRequired();
        builder.Property(i => i.StorageKey).HasColumnName("storage_key").HasMaxLength(1024).IsRequired();
        builder.Property(i => i.PreviewStorageBackend).HasColumnName("preview_storage_backend").HasMaxLength(50);
        builder.Property(i => i.PreviewStorageKey).HasColumnName("preview_storage_key").HasMaxLength(1024);
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.HasIndex(i => i.UserId).HasDatabaseName("ix_wbd003_user_id");
    }
}
