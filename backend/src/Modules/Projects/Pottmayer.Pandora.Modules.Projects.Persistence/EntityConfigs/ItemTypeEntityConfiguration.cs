using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ItemTypeEntityConfiguration : IEntityTypeConfiguration<ItemType>
{
    public void Configure(EntityTypeBuilder<ItemType> builder)
    {
        builder.ToTable("prj004_item_type", ProjectsModule.Schema);
        builder.HasKey(t => t.Id).HasName("pk_prj004");

        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(t => t.BacklogLevelId).HasColumnName("backlog_level_id").IsRequired();
        builder.Property(t => t.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(t => t.Icon).HasColumnName("icon").HasMaxLength(40);
        builder.Property(t => t.Color).HasColumnName("color").HasMaxLength(7).IsRequired();
        builder.Property(t => t.AllowedParentTypeIds).HasColumnName("allowed_parent_type_ids").HasColumnType("uuid[]").IsRequired();
        builder.Property(t => t.DescriptionTemplate).HasColumnName("description_template");
        builder.Property(t => t.HiddenSystemFields).HasColumnName("hidden_system_fields").HasColumnType("text[]").IsRequired();
        builder.Property(t => t.IsEnabled).HasColumnName("is_enabled").IsRequired();
        builder.Property(t => t.Position).HasColumnName("position").IsRequired();

        builder.HasMany(t => t.States).WithOne().HasForeignKey(s => s.ItemTypeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.States).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(t => t.Transitions).WithOne().HasForeignKey(x => x.ItemTypeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(t => t.Transitions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
