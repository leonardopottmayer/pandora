using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class PositionEntityConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("car003_position", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car003");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.CompanyId).HasColumnName("company_id").IsRequired();
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(120).IsRequired();
        builder.Property(x => x.EmploymentType).HasColumnName("employment_type").HasMaxLength(20).IsRequired();
        builder.Property(x => x.WorkMode).HasColumnName("work_mode").HasMaxLength(20);
        builder.Property(x => x.StartDate).HasColumnName("start_date").IsRequired();
        builder.Property(x => x.EndDate).HasColumnName("end_date");
        builder.Property(x => x.Summary).HasColumnName("summary").HasMaxLength(2_000);
        builder.Property(x => x.NotesPageId).HasColumnName("notes_page_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
