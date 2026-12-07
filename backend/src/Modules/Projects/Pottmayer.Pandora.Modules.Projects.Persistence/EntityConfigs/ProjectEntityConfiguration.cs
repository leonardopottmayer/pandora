using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ProjectEntityConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("prj001_project", ProjectsModule.Schema);
        builder.HasKey(p => p.Id).HasName("pk_prj001");

        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.Key).HasColumnName("key").HasMaxLength(10).IsRequired();
        builder.Property(p => p.Name).HasColumnName("name").HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasColumnName("description");
        builder.Property(p => p.Template).HasColumnName("template")
            .HasConversion(v => v.Value, v => ProcessTemplate.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(p => p.ItemSequence).HasColumnName("item_sequence").IsRequired();
        builder.Property(p => p.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(p => p.ArchivedAt).HasColumnName("archived_at");
        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(p => p.Members).WithOne().HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Members).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.KeyAliases).WithOne().HasForeignKey(a => a.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.KeyAliases).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
