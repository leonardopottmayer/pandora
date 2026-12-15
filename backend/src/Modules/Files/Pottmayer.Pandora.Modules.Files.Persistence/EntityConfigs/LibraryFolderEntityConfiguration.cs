using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Files.Persistence.EntityConfigs;

internal sealed class LibraryFolderEntityConfiguration : IEntityTypeConfiguration<LibraryFolder>
{
    public void Configure(EntityTypeBuilder<LibraryFolder> builder)
    {
        builder.ToTable("fil007_library_folder", FilesModule.Schema);
        builder.HasKey(f => f.Id).HasName("pk_fil007");

        builder.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(f => f.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(f => f.ParentId).HasColumnName("parent_id");
        // Declared so EF moves the children before deleting a folder (the FKs have no cascade).
        builder.HasOne<LibraryFolder>().WithMany().HasForeignKey(f => f.ParentId)
            .HasConstraintName("fk_fil007_parent_id").OnDelete(DeleteBehavior.NoAction);
        builder.Property(f => f.Name).HasColumnName("name").HasMaxLength(LibraryFolder.NameMaxLength).IsRequired();
        builder.Property(f => f.Module).HasColumnName("module").HasMaxLength(20);

        builder.Property(f => f.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(f => f.CreatedBy).HasColumnName("created_by");
        builder.Property(f => f.UpdatedAt).HasColumnName("updated_at");
        builder.Property(f => f.UpdatedBy).HasColumnName("updated_by");
    }
}
