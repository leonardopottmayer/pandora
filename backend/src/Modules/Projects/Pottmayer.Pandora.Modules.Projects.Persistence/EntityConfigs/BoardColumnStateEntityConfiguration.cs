using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class BoardColumnStateEntityConfiguration : IEntityTypeConfiguration<BoardColumnState>
{
    public void Configure(EntityTypeBuilder<BoardColumnState> builder)
    {
        builder.ToTable("prj018_board_column_state", ProjectsModule.Schema);
        builder.HasKey(s => new { s.ColumnId, s.ItemTypeId }).HasName("pk_prj018");

        builder.Property(s => s.ColumnId).HasColumnName("column_id").IsRequired();
        builder.Property(s => s.ItemTypeId).HasColumnName("item_type_id").IsRequired();
        builder.Property(s => s.StateId).HasColumnName("state_id").IsRequired();
    }
}
