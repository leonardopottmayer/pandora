using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class BoardEntityConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> builder)
    {
        builder.ToTable("wbd001_board", WhiteboardsModule.Schema);

        builder.HasKey(b => b.Id).HasName("pk_wbd001");

        builder.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(b => b.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(b => b.Name).HasColumnName("name").HasMaxLength(Board.NameMaxLength).IsRequired();
        builder.Property(b => b.ItemCount).HasColumnName("item_count").IsRequired();
        builder.Property(b => b.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
        builder.Property(b => b.PictureStorageBackend).HasColumnName("picture_storage_backend").HasMaxLength(50);
        builder.Property(b => b.PictureStorageKey).HasColumnName("picture_storage_key").HasMaxLength(1024);
        builder.Property(b => b.PictureVersion).HasColumnName("picture_version");
        builder.Property(b => b.PictureTakenAt).HasColumnName("picture_taken_at");
        builder.Property(b => b.PictureX).HasColumnName("picture_x");
        builder.Property(b => b.PictureY).HasColumnName("picture_y");
        builder.Property(b => b.PictureW).HasColumnName("picture_w");
        builder.Property(b => b.PictureH).HasColumnName("picture_h");
        builder.Property(b => b.ArchivedAt).HasColumnName("archived_at");
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(b => b.UpdatedAt).HasColumnName("updated_at");
    }
}
