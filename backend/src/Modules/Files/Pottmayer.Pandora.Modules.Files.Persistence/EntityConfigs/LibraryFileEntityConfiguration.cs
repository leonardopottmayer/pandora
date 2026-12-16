using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Files.Persistence.EntityConfigs;

internal sealed class LibraryFileEntityConfiguration : IEntityTypeConfiguration<LibraryFile>
{
    public void Configure(EntityTypeBuilder<LibraryFile> builder)
    {
        builder.ToTable("fil008_library_file", FilesModule.Schema);
        builder.HasKey(f => f.Id).HasName("pk_fil008");

        builder.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(f => f.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(f => f.FolderId).HasColumnName("folder_id");
        builder.HasOne<LibraryFolder>().WithMany().HasForeignKey(f => f.FolderId)
            .HasConstraintName("fk_fil008_folder_id").OnDelete(DeleteBehavior.NoAction);
        builder.Property(f => f.Name).HasColumnName("name").HasMaxLength(LibraryFile.NameMaxLength).IsRequired();
        builder.Property(f => f.OriginalFileName).HasColumnName("original_file_name").HasMaxLength(LibraryFile.NameMaxLength).IsRequired();
        builder.Property(f => f.Extension).HasColumnName("extension").HasMaxLength(LibraryFile.ExtensionMaxLength);
        builder.Property(f => f.ContentType).HasColumnName("content_type").HasMaxLength(255).IsRequired();
        builder.Property(f => f.Category)
               .HasColumnName("category")
               .HasConversion(c => c.Value, v => FileCategory.FromValue(v))
               .HasMaxLength(20)
               .IsRequired();
        builder.Property(f => f.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(f => f.Fingerprint).HasColumnName("fingerprint").HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(f => f.Width).HasColumnName("width");
        builder.Property(f => f.Height).HasColumnName("height");
        builder.Property(f => f.StorageBackend).HasColumnName("storage_backend").HasMaxLength(50).IsRequired();
        builder.Property(f => f.StorageKey).HasColumnName("storage_key").HasMaxLength(1024).IsRequired();

        builder.Property(f => f.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(f => f.CreatedBy).HasColumnName("created_by");
        builder.Property(f => f.UpdatedAt).HasColumnName("updated_at");
        builder.Property(f => f.UpdatedBy).HasColumnName("updated_by");
    }
}
