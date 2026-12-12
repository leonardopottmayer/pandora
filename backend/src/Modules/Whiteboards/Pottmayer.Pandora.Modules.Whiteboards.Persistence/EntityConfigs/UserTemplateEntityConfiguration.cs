using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.EntityConfigs;

internal sealed class UserTemplateEntityConfiguration : IEntityTypeConfiguration<UserTemplate>
{
    public void Configure(EntityTypeBuilder<UserTemplate> builder)
    {
        builder.ToTable("wbd004_user_template", WhiteboardsModule.Schema);

        builder.HasKey(t => t.Id).HasName("pk_wbd004");

        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(t => t.Name).HasColumnName("name").HasMaxLength(UserTemplate.NameMaxLength).IsRequired();
        builder.Property(t => t.Document).HasColumnName("document").HasColumnType("jsonb").IsRequired();
        builder.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");
    }
}
