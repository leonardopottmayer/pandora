using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Files.Persistence.EntityConfigs;

internal sealed class LibraryRenditionEntityConfiguration : IEntityTypeConfiguration<LibraryRendition>
{
    public void Configure(EntityTypeBuilder<LibraryRendition> builder)
    {
        builder.ToTable("fil009_library_rendition", FilesModule.Schema);
        builder.HasKey(r => r.Id).HasName("pk_fil009");

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.FileId).HasColumnName("file_id").IsRequired();
        builder.Property(r => r.Purpose).HasColumnName("purpose").HasMaxLength(20).IsRequired();
        builder.Property(r => r.Width).HasColumnName("width").IsRequired();
        builder.Property(r => r.Height).HasColumnName("height").IsRequired();
        builder.Property(r => r.ContentType).HasColumnName("content_type").HasMaxLength(255).IsRequired();
        builder.Property(r => r.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(r => r.StorageBackend).HasColumnName("storage_backend").HasMaxLength(50).IsRequired();
        builder.Property(r => r.StorageKey).HasColumnName("storage_key").HasMaxLength(1024).IsRequired();
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();

        // Declared so EF inserts the file before its thumbnail when both are written together.
        builder.HasOne<LibraryFile>().WithMany().HasForeignKey(r => r.FileId)
            .HasConstraintName("fk_fil009_file_id").OnDelete(DeleteBehavior.Cascade);
    }
}
