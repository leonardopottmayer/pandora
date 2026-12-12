using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class FolderEntityConfiguration : IEntityTypeConfiguration<Folder>
{
    public void Configure(EntityTypeBuilder<Folder> builder)
    {
        builder.ToTable("wbd011_folder", WhiteboardsModule.Schema);

        builder.HasKey(f => f.Id).HasName("pk_wbd011");

        builder.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(f => f.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(f => f.ParentId).HasColumnName("parent_id");
        builder.Property(f => f.Name).HasColumnName("name").HasMaxLength(Folder.NameMaxLength).IsRequired();
        builder.Property(f => f.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
