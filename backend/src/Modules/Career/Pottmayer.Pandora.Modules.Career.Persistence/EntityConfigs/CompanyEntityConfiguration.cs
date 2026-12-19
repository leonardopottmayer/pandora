using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class CompanyEntityConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("car002_company", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car002");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(Company.NameMaxLength).IsRequired();
        builder.Property(x => x.Website).HasColumnName("website").HasMaxLength(Text.UrlMaxLength);
        builder.Property(x => x.Location).HasColumnName("location").HasMaxLength(120);
        builder.Property(x => x.NotesPageId).HasColumnName("notes_page_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
