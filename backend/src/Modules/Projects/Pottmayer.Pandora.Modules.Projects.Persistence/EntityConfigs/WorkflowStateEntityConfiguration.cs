using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class WorkflowStateEntityConfiguration : IEntityTypeConfiguration<WorkflowState>
{
    public void Configure(EntityTypeBuilder<WorkflowState> builder)
    {
        builder.ToTable("prj005_state", ProjectsModule.Schema);
        builder.HasKey(s => s.Id).HasName("pk_prj005");

        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.ItemTypeId).HasColumnName("item_type_id").IsRequired();
        builder.Property(s => s.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(s => s.Color).HasColumnName("color").HasMaxLength(7).IsRequired();
        builder.Property(s => s.Category).HasColumnName("category")
            .HasConversion(v => v.Value, v => StateCategory.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(s => s.Position).HasColumnName("position").IsRequired();
    }
}
