using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class BoardEntityConfiguration : IEntityTypeConfiguration<Board>
{
    public void Configure(EntityTypeBuilder<Board> builder)
    {
        builder.ToTable("prj016_board", ProjectsModule.Schema);
        builder.HasKey(b => b.Id).HasName("pk_prj016");

        builder.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(b => b.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(b => b.BacklogLevelId).HasColumnName("backlog_level_id").IsRequired();
        builder.Property(b => b.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
        builder.Property(b => b.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(b => b.CardFields).HasColumnName("card_fields").HasColumnType("text[]").IsRequired();
        builder.Property(b => b.IsDefault).HasColumnName("is_default").IsRequired();
        builder.Property(b => b.Position).HasColumnName("position").IsRequired();
        builder.Property(b => b.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(b => b.Filter).HasColumnName("filter").HasColumnType("jsonb");
        builder.Property(b => b.StyleRules).HasColumnName("style_rules").HasColumnType("jsonb").IsRequired();

        builder.Ignore(b => b.DefaultLane);
        builder.Ignore(b => b.IsSprint);
        builder.HasMany(b => b.Columns).WithOne().HasForeignKey(c => c.BoardId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.Columns).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(b => b.Lanes).WithOne().HasForeignKey(l => l.BoardId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.Lanes).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
