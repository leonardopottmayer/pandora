using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class ImportEntityConfiguration : IEntityTypeConfiguration<Import>
{
    public void Configure(EntityTypeBuilder<Import> builder)
    {
        builder.ToTable("car012_import", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car012");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Source).HasColumnName("source").HasMaxLength(10).IsRequired();
        builder.Property(x => x.Origin).HasColumnName("origin").HasMaxLength(10).IsRequired();
        builder.Property(x => x.LibraryFileId).HasColumnName("library_file_id");
        builder.Property(x => x.Text).HasColumnName("text");
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
        builder.Property(x => x.Error).HasColumnName("error").HasMaxLength(Import.ErrorMaxLength);
        builder.Property(x => x.StartedAt).HasColumnName("started_at");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
