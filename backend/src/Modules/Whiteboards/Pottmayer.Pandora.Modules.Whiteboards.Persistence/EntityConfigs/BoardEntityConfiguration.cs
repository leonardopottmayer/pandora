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
        builder.Property(b => b.FolderId).HasColumnName("folder_id");
        builder.Property(b => b.ItemCount).HasColumnName("item_count").IsRequired();
        builder.Property(b => b.ArchivedAt).HasColumnName("archived_at");
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(b => b.UpdatedAt).HasColumnName("updated_at");
    }
}
