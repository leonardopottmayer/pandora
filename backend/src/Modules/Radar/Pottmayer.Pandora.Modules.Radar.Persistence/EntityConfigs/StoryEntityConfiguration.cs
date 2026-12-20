using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class StoryEntityConfiguration : IEntityTypeConfiguration<Story>
{
    public void Configure(EntityTypeBuilder<Story> builder)
    {
        builder.ToTable("rdr006_story", RadarModule.Schema);
        builder.HasKey(s => s.Id).HasName("pk_rdr006");
        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(s => s.RadarId).HasColumnName("radar_id").IsRequired();
        builder.Property(s => s.Title).HasColumnName("title").HasMaxLength(Story.TitleMaxLength).IsRequired();
        builder.Property(s => s.FirstSeenAt).HasColumnName("first_seen_at").IsRequired();
        builder.Property(s => s.LastSeenAt).HasColumnName("last_seen_at").IsRequired();
        builder.Property(s => s.ItemCount).HasColumnName("item_count").IsRequired();
    }
}
