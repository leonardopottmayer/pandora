using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class AreaEntityConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> builder)
    {
        builder.ToTable("prj009_area", ProjectsModule.Schema);
        builder.HasKey(a => a.Id).HasName("pk_prj009");

        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(a => a.ParentId).HasColumnName("parent_id");
        builder.Property(a => a.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(a => a.Position).HasColumnName("position").IsRequired();

        // Mapped so EF deletes a subtree children first.
        builder.HasOne<Area>().WithMany().HasForeignKey(a => a.ParentId).OnDelete(DeleteBehavior.Cascade);
    }
}
