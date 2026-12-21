using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class SourceEntityConfiguration : IEntityTypeConfiguration<Source>
{
    public void Configure(EntityTypeBuilder<Source> builder)
    {
        builder.ToTable("rdr002_source", RadarModule.Schema);

        builder.HasKey(s => s.Id).HasName("pk_rdr002");

        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(s => s.RadarId).HasColumnName("radar_id").IsRequired();
        builder.Property(s => s.Plugin).HasColumnName("plugin").HasMaxLength(30).IsRequired();
        builder.Property(s => s.Name).HasColumnName("name").HasMaxLength(Source.NameMaxLength).IsRequired();
        builder.Property(s => s.IconUrl).HasColumnName("icon_url");
        builder.Property(s => s.Config).HasColumnName("config").HasJsonConversion().IsRequired();
        builder.Property(s => s.Filters).HasColumnName("filters").HasJsonConversion().IsRequired();
        builder.Property(s => s.Delivery).HasColumnName("delivery").HasMaxLength(10).IsRequired();
        builder.Property(s => s.IntervalMinutes).HasColumnName("interval_minutes").IsRequired();
        builder.Property(s => s.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
        builder.Property(s => s.FetchState).HasColumnName("fetch_state").HasColumnType("jsonb");
        builder.Property(s => s.LastFetchedAt).HasColumnName("last_fetched_at");
        builder.Property(s => s.LastError).HasColumnName("last_error");
        builder.Property(s => s.FailureCount).HasColumnName("failure_count").IsRequired();
        builder.Property(s => s.FirstFetchedAt).HasColumnName("first_fetched_at");
        builder.Property(s => s.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at");
    }
}
