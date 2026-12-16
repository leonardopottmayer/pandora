using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Files.Persistence.EntityConfigs;

internal sealed class TagEntityConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("fil010_tag", FilesModule.Schema);
        builder.HasKey(t => t.Id).HasName("pk_fil010");

        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(t => t.Name).HasColumnName("name").HasMaxLength(Tag.NameMaxLength).IsRequired();
        builder.Property(t => t.Color).HasColumnName("color").HasMaxLength(Tag.ColorMaxLength);
        builder.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
