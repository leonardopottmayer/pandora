using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class BoardItemEntityConfiguration : IEntityTypeConfiguration<BoardItem>
{
    public void Configure(EntityTypeBuilder<BoardItem> builder)
    {
        builder.ToTable("prj020_board_item", ProjectsModule.Schema);
        builder.HasKey(i => new { i.BoardId, i.ItemId }).HasName("pk_prj020");

        builder.Property(i => i.BoardId).HasColumnName("board_id").IsRequired();
        builder.Property(i => i.ItemId).HasColumnName("item_id").IsRequired();
        builder.Property(i => i.ColumnId).HasColumnName("column_id").IsRequired();
        builder.Property(i => i.LaneId).HasColumnName("lane_id").IsRequired();
    }
}
