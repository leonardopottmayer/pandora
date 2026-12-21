using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class RadarItemEntityConfiguration : IEntityTypeConfiguration<RadarItem>
{
    public void Configure(EntityTypeBuilder<RadarItem> builder)
    {
        builder.ToTable("rdr005_radar_item", RadarModule.Schema);

        builder.HasKey(r => r.Id).HasName("pk_rdr005");

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(r => r.RadarId).HasColumnName("radar_id").IsRequired();
        builder.Property(r => r.ItemId).HasColumnName("item_id").IsRequired();
        builder.Property(r => r.SourceId).HasColumnName("source_id");
        builder.Property(r => r.TopicId).HasColumnName("topic_id");
        builder.Property(r => r.StoryId).HasColumnName("story_id");
        // Declared so EF inserts a new story before the item that joins it in the same save.
        builder.HasOne<Story>().WithMany().HasForeignKey(r => r.StoryId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(r => r.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
        builder.Property(r => r.FilterReason).HasColumnName("filter_reason").HasMaxLength(60);
        builder.Property(r => r.Relevance).HasColumnName("relevance");
        builder.Property(r => r.Quality).HasColumnName("quality");
        builder.Property(r => r.Summary).HasColumnName("summary");
        builder.Property(r => r.Reason).HasColumnName("reason");
        builder.Property(r => r.QualityReason).HasColumnName("quality_reason");
        builder.Property(r => r.Tags).HasColumnName("tags").IsRequired();
        builder.Property(r => r.MustHave).HasColumnName("must_have").IsRequired();
        builder.Property(r => r.Discovery).HasColumnName("discovery").IsRequired();
        builder.Property(r => r.Feedback).HasColumnName("feedback").HasMaxLength(4);
        builder.Property(r => r.Saved).HasColumnName("saved").IsRequired();
        builder.Property(r => r.ReadAt).HasColumnName("read_at");
        builder.Property(r => r.NotifiedAt).HasColumnName("notified_at");
        builder.Property(r => r.DigestedAt).HasColumnName("digested_at");
        builder.Property(r => r.Attempts).HasColumnName("attempts").IsRequired();
        builder.Property(r => r.ScoredAt).HasColumnName("scored_at");
        builder.Property(r => r.QualityAt).HasColumnName("quality_at");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");
    }
}
