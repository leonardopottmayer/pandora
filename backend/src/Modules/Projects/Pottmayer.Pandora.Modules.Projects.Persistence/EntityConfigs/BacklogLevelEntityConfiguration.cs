using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class BacklogLevelEntityConfiguration : IEntityTypeConfiguration<BacklogLevel>
{
    public void Configure(EntityTypeBuilder<BacklogLevel> builder)
    {
        builder.ToTable("prj003_backlog_level", ProjectsModule.Schema);
        builder.HasKey(l => l.Id).HasName("pk_prj003");

        builder.Property(l => l.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(l => l.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(l => l.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(l => l.Kind).HasColumnName("kind")
            .HasConversion(v => v.Value, v => LevelKind.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(l => l.Position).HasColumnName("position").IsRequired();
    }
}
