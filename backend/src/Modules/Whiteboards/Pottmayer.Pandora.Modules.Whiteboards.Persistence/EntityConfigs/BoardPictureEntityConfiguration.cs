using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class BoardPictureEntityConfiguration : IEntityTypeConfiguration<BoardPicture>
{
    public void Configure(EntityTypeBuilder<BoardPicture> builder)
    {
        builder.ToTable("wbd003_board_picture", WhiteboardsModule.Schema);

        builder.HasKey(p => p.Id).HasName("pk_wbd003");

        builder.Property(p => p.Id).HasColumnName("board_id").ValueGeneratedNever();
        builder.Property(p => p.StorageBackend).HasColumnName("storage_backend").HasMaxLength(50).IsRequired();
        builder.Property(p => p.StorageKey).HasColumnName("storage_key").HasMaxLength(1024).IsRequired();
        builder.Property(p => p.DocumentVersion).HasColumnName("document_version").IsRequired();
        builder.Property(p => p.X).HasColumnName("x").IsRequired();
        builder.Property(p => p.Y).HasColumnName("y").IsRequired();
        builder.Property(p => p.W).HasColumnName("w").IsRequired();
        builder.Property(p => p.H).HasColumnName("h").IsRequired();
        builder.Property(p => p.TakenAt).HasColumnName("taken_at").IsRequired();
    }
}
