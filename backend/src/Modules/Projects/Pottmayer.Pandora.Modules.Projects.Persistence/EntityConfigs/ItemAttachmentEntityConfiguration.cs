using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class ItemAttachmentEntityConfiguration : IEntityTypeConfiguration<ItemAttachment>
{
    public void Configure(EntityTypeBuilder<ItemAttachment> builder)
    {
        builder.ToTable("prj023_attachment", ProjectsModule.Schema);
        builder.HasKey(a => a.Id).HasName("pk_prj023");

        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.ItemId).HasColumnName("item_id").IsRequired();
        builder.Property(a => a.FileName).HasColumnName("file_name").HasMaxLength(255).IsRequired();
        builder.Property(a => a.ContentType).HasColumnName("content_type").HasMaxLength(255).IsRequired();
        builder.Property(a => a.SizeBytes).HasColumnName("size_bytes").IsRequired();
        builder.Property(a => a.StorageBackend).HasColumnName("storage_backend").HasMaxLength(20).IsRequired();
        builder.Property(a => a.StorageKey).HasColumnName("storage_key").HasMaxLength(255).IsRequired();
        builder.Property(a => a.UploadedBy).HasColumnName("uploaded_by").IsRequired();
        builder.Property(a => a.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
