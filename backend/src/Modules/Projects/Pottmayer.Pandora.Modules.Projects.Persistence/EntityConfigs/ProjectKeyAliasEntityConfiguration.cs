using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ProjectKeyAliasEntityConfiguration : IEntityTypeConfiguration<ProjectKeyAlias>
{
    public void Configure(EntityTypeBuilder<ProjectKeyAlias> builder)
    {
        builder.ToTable("prj026_project_key_alias", ProjectsModule.Schema);
        builder.HasKey(a => a.Key).HasName("pk_prj026");

        builder.Property(a => a.Key).HasColumnName("key").HasMaxLength(10).ValueGeneratedNever();
        builder.Property(a => a.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(a => a.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
