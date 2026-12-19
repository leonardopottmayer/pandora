using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class ProjectEntityConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("car005_project", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car005");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.PositionId).HasColumnName("position_id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
        builder.Property(x => x.Context).HasColumnName("context").HasMaxLength(Project.TextMaxLength);
        builder.Property(x => x.Role).HasColumnName("role").HasMaxLength(120);
        builder.Property(x => x.Summary).HasColumnName("summary").HasMaxLength(Project.TextMaxLength);
        builder.Property(x => x.Impact).HasColumnName("impact").HasMaxLength(Project.TextMaxLength);
        builder.Property(x => x.StartDate).HasColumnName("start_date");
        builder.Property(x => x.EndDate).HasColumnName("end_date");
        builder.Property(x => x.Url).HasColumnName("url").HasMaxLength(Text.UrlMaxLength);
        builder.Property(x => x.RepositoryUrl).HasColumnName("repository_url").HasMaxLength(Text.UrlMaxLength);
        builder.Property(x => x.NotesPageId).HasColumnName("notes_page_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
