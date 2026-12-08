using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ProjectMemberEntityConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("prj002_member", ProjectsModule.Schema);
        builder.HasKey(m => new { m.ProjectId, m.UserId }).HasName("pk_prj002");

        builder.Property(m => m.ProjectId).HasColumnName("project_id").ValueGeneratedNever();
        builder.Property(m => m.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(m => m.Role).HasColumnName("role")
            .HasConversion(v => v.Value, v => ProjectRole.FromValue(v)).HasMaxLength(10).IsRequired();
        builder.Property(m => m.AddedAt).HasColumnName("added_at").IsRequired();
    }
}
