using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class BoardImageEntityConfiguration : IEntityTypeConfiguration<BoardImage>
{
    public void Configure(EntityTypeBuilder<BoardImage> builder)
    {
        builder.ToTable("wbd005_image", WhiteboardsModule.Schema);

        builder.HasKey(i => i.Id).HasName("pk_wbd005");

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(i => i.BoardId).HasColumnName("board_id");
        builder.Property(i => i.LibraryFileId).HasColumnName("library_file_id").IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
