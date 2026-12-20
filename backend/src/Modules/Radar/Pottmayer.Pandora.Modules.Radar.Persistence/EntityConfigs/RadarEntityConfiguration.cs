using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.EntityConfigs;

internal sealed class RadarEntityConfiguration : IEntityTypeConfiguration<UserRadar>
{
    public void Configure(EntityTypeBuilder<UserRadar> builder)
    {
        builder.ToTable("rdr001_radar", RadarModule.Schema);

        builder.HasKey(r => r.Id).HasName("pk_rdr001");

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(r => r.Name).HasColumnName("name").HasMaxLength(UserRadar.NameMaxLength).IsRequired();
        builder.Property(r => r.Icon).HasColumnName("icon").HasMaxLength(UserRadar.IconMaxLength);
        builder.Property(r => r.Color).HasColumnName("color").HasMaxLength(7).IsFixedLength();
        builder.Property(r => r.Position).HasColumnName("position").IsRequired();
        builder.Property(r => r.InterestProfile).HasColumnName("interest_profile").HasMaxLength(UserRadar.ProfileMaxLength);
        builder.Property(r => r.MustHave).HasColumnName("must_have").IsRequired();
        builder.Property(r => r.Blocked).HasColumnName("blocked").IsRequired();
        builder.Property(r => r.MinRelevance).HasColumnName("min_relevance").IsRequired();
        builder.Property(r => r.MinQuality).HasColumnName("min_quality").IsRequired();
        builder.Property(r => r.GroupStories).HasColumnName("group_stories").IsRequired();
        builder.Property(r => r.Briefing).HasColumnName("briefing").IsRequired();
        builder.Property(r => r.DigestFrequency).HasColumnName("digest_frequency").HasMaxLength(10).IsRequired();
        builder.Property(r => r.DigestTime).HasColumnName("digest_time").IsRequired();
        builder.Property(r => r.DigestWeekday).HasColumnName("digest_weekday").IsRequired();
        builder.Property(r => r.DigestMaxItems).HasColumnName("digest_max_items").IsRequired();
        builder.Property(r => r.DiscoveryShare).HasColumnName("discovery_share").IsRequired();
        builder.Property(r => r.ArchivedAt).HasColumnName("archived_at");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");
    }
}
