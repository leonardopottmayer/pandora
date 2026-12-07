using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class BoardLaneEntityConfiguration : IEntityTypeConfiguration<BoardLane>
{
    public void Configure(EntityTypeBuilder<BoardLane> builder)
    {
        builder.ToTable("prj019_board_lane", ProjectsModule.Schema);
        builder.HasKey(l => l.Id).HasName("pk_prj019");

        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(l => l.BoardId).HasColumnName("board_id").IsRequired();
        builder.Property(l => l.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(l => l.IsDefault).HasColumnName("is_default").IsRequired();
        builder.Property(l => l.Position).HasColumnName("position").IsRequired();
    }
}
