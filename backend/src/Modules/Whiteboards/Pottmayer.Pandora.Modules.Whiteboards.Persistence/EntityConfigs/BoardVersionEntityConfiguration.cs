using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class BoardVersionEntityConfiguration : IEntityTypeConfiguration<BoardVersion>
{
    public void Configure(EntityTypeBuilder<BoardVersion> builder)
    {
        builder.ToTable("wbd007_board_version", WhiteboardsModule.Schema);

        builder.HasKey(v => v.Id).HasName("pk_wbd007");

        builder.Property(v => v.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(v => v.BoardId).HasColumnName("board_id").IsRequired();
        builder.Property(v => v.Number).HasColumnName("number").IsRequired();
        builder.Property(v => v.Source).HasColumnName("source")
            .HasConversion(s => s.Value, s => BoardVersionSource.FromValue(s)).HasMaxLength(20).IsRequired();
        builder.Property(v => v.RestoredFrom).HasColumnName("restored_from");
        builder.Property(v => v.Name).HasColumnName("name").HasMaxLength(BoardVersion.NameMaxLength);
        builder.Property(v => v.ItemCount).HasColumnName("item_count").IsRequired();
        builder.Property(v => v.Document).HasColumnName("document").HasColumnType("jsonb").IsRequired();
        builder.Property(v => v.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
