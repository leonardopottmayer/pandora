using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ItemTypeFieldEntityConfiguration : IEntityTypeConfiguration<ItemTypeField>
{
    public void Configure(EntityTypeBuilder<ItemTypeField> builder)
    {
        builder.ToTable("prj008_item_type_field", ProjectsModule.Schema);
        builder.HasKey(f => new { f.ItemTypeId, f.FieldId }).HasName("pk_prj008");

        builder.Property(f => f.ItemTypeId).HasColumnName("item_type_id").IsRequired();
        builder.Property(f => f.FieldId).HasColumnName("field_id").IsRequired();
        builder.Property(f => f.IsRequired).HasColumnName("is_required").IsRequired();
        builder.Property(f => f.DefaultValue).HasColumnName("default_value").HasColumnType("jsonb");
        builder.Property(f => f.Position).HasColumnName("position").IsRequired();
    }
}
