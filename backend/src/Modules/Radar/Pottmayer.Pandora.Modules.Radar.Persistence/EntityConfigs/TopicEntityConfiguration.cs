using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class TopicEntityConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable("rdr003_topic", RadarModule.Schema);
        builder.HasKey(t => t.Id).HasName("pk_rdr003");
        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(t => t.RadarId).HasColumnName("radar_id").IsRequired();
        builder.Property(t => t.Query).HasColumnName("query").HasMaxLength(Topic.QueryMaxLength).IsRequired();
        builder.Property(t => t.Language).HasColumnName("language").HasMaxLength(10);
        builder.Property(t => t.Plugins).HasColumnName("plugins").IsRequired();
        builder.Property(t => t.Filters).HasColumnName("filters").HasJsonConversion().IsRequired();
        builder.Property(t => t.Delivery).HasColumnName("delivery").HasMaxLength(10).IsRequired();
        builder.Property(t => t.IntervalMinutes).HasColumnName("interval_minutes").IsRequired();
        builder.Property(t => t.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
        builder.Property(t => t.FetchState).HasColumnName("fetch_state").HasColumnType("jsonb");
        builder.Property(t => t.LastFetchedAt).HasColumnName("last_fetched_at");
        builder.Property(t => t.LastError).HasColumnName("last_error");
        builder.Property(t => t.FailureCount).HasColumnName("failure_count").IsRequired();
        builder.Property(t => t.FirstFetchedAt).HasColumnName("first_fetched_at");
        builder.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at");
    }
}
