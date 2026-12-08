using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class SavedQueryEntityConfiguration : IEntityTypeConfiguration<SavedQuery>
{
    public void Configure(EntityTypeBuilder<SavedQuery> builder)
    {
        builder.ToTable("prj022_saved_query", ProjectsModule.Schema);
        builder.HasKey(q => q.Id).HasName("pk_prj022");

        builder.Property(q => q.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(q => q.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(q => q.OwnerId).HasColumnName("owner_id").IsRequired();
        builder.Property(q => q.Name).HasColumnName("name").HasMaxLength(SavedQuery.NameMaxLength).IsRequired();
        builder.Property(q => q.Query).HasColumnName("query").HasColumnType("jsonb").IsRequired();
        builder.Property(q => q.IsShared).HasColumnName("is_shared").IsRequired();
        builder.Property(q => q.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(q => q.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
