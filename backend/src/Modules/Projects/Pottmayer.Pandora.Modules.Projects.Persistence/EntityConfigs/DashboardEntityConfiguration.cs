using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class DashboardEntityConfiguration : IEntityTypeConfiguration<Dashboard>
{
    public void Configure(EntityTypeBuilder<Dashboard> builder)
    {
        builder.ToTable("prj025_dashboard", ProjectsModule.Schema);
        builder.HasKey(d => d.Id).HasName("pk_prj025");

        builder.Property(d => d.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(d => d.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(d => d.OwnerId).HasColumnName("owner_id").IsRequired();
        builder.Property(d => d.Name).HasColumnName("name").HasMaxLength(Dashboard.NameMaxLength).IsRequired();
        builder.Property(d => d.IsShared).HasColumnName("is_shared").IsRequired();
        builder.Property(d => d.Widgets).HasColumnName("widgets").HasColumnType("jsonb").IsRequired();
        builder.Property(d => d.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(d => d.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
