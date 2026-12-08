using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class BoardColumnEntityConfiguration : IEntityTypeConfiguration<BoardColumn>
{
    public void Configure(EntityTypeBuilder<BoardColumn> builder)
    {
        builder.ToTable("prj017_board_column", ProjectsModule.Schema);
        builder.HasKey(c => c.Id).HasName("pk_prj017");

        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.BoardId).HasColumnName("board_id").IsRequired();
        builder.Property(c => c.ParentId).HasColumnName("parent_id");
        builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(c => c.Color).HasColumnName("color").HasMaxLength(7);
        builder.Property(c => c.WipLimit).HasColumnName("wip_limit");
        builder.Property(c => c.DefinitionOfDone).HasColumnName("definition_of_done");
        builder.Property(c => c.Position).HasColumnName("position").IsRequired();

        // Mapped so EF deletes a subtree children first and inserts parents first.
        builder.HasOne<BoardColumn>().WithMany().HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(c => c.States).WithOne().HasForeignKey(s => s.ColumnId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.States).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
