using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class CustomFieldEntityConfiguration : IEntityTypeConfiguration<CustomField>
{
    public void Configure(EntityTypeBuilder<CustomField> builder)
    {
        builder.ToTable("prj007_field", ProjectsModule.Schema);
        builder.HasKey(f => f.Id).HasName("pk_prj007");

        builder.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(f => f.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(f => f.Name).HasColumnName("name").HasMaxLength(CustomField.NameMaxLength).IsRequired();
        builder.Property(f => f.Type).HasColumnName("type")
            .HasConversion(v => v.Value, v => FieldType.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(f => f.Config).HasColumnName("config").HasColumnType("jsonb").IsRequired();
        builder.Property(f => f.Position).HasColumnName("position").IsRequired();
        builder.Property(f => f.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
