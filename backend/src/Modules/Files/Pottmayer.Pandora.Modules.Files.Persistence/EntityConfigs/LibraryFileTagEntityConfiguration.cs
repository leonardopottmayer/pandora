using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Files.Persistence.EntityConfigs;

internal sealed class LibraryFileTagEntityConfiguration : IEntityTypeConfiguration<LibraryFileTag>
{
    public void Configure(EntityTypeBuilder<LibraryFileTag> builder)
    {
        builder.ToTable("fil011_library_file_tag", FilesModule.Schema);
        builder.HasKey(t => new { t.FileId, t.TagId }).HasName("pk_fil011");

        builder.Property(t => t.FileId).HasColumnName("file_id").IsRequired();
        builder.Property(t => t.TagId).HasColumnName("tag_id").IsRequired();
    }
}
