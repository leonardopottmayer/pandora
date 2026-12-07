using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ReleaseEntityConfiguration : IEntityTypeConfiguration<Release>
{
    public void Configure(EntityTypeBuilder<Release> builder)
    {
        builder.ToTable("prj011_release", ProjectsModule.Schema);
        builder.HasKey(r => r.Id).HasName("pk_prj011");

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(r => r.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(r => r.TargetDate).HasColumnName("target_date");
        builder.Property(r => r.State).HasColumnName("state").HasMaxLength(20).IsRequired();
        builder.Property(r => r.Description).HasColumnName("description");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
