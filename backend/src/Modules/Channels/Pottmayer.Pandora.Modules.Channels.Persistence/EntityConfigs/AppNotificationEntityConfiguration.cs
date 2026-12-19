using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Channels.Persistence.EntityConfigs;

internal sealed class AppNotificationEntityConfiguration : IEntityTypeConfiguration<AppNotification>
{
    public void Configure(EntityTypeBuilder<AppNotification> builder)
    {
        builder.ToTable("chn008_app_notification", ChannelsModule.Schema);

        builder.HasKey(n => n.Id)
               .HasName("pk_chn008");

        builder.Property(n => n.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(n => n.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(n => n.Category).HasColumnName("category").HasMaxLength(100).IsRequired();
        builder.Property(n => n.ProcessKey).HasColumnName("process_key").HasMaxLength(200);
        builder.Property(n => n.State).HasColumnName("state").HasMaxLength(20);
        builder.Property(n => n.Step).HasColumnName("step");
        builder.Property(n => n.Steps).HasColumnName("steps");
        builder.Property(n => n.Title).HasColumnName("title").HasMaxLength(300).IsRequired();
        builder.Property(n => n.Body).HasColumnName("body").IsRequired();
        builder.Property(n => n.Link).HasColumnName("link").HasMaxLength(500);
        builder.Property(n => n.ReadAt).HasColumnName("read_at");

        builder.Ignore(n => n.IsRead);

        builder.Property(n => n.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(n => n.CreatedBy).HasColumnName("created_by");
        builder.Property(n => n.UpdatedAt).HasColumnName("updated_at");
        builder.Property(n => n.UpdatedBy).HasColumnName("updated_by");
    }
}
