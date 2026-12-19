using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class RuleProfileEntityConfiguration : IEntityTypeConfiguration<RuleProfile>
{
    public void Configure(EntityTypeBuilder<RuleProfile> builder)
    {
        builder.ToTable("car014_rule_profile", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car014");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Language).HasColumnName("language").HasMaxLength(10).IsRequired();
        builder.Property(x => x.MaxPages).HasColumnName("max_pages").HasColumnType("smallint");
        builder.Property(x => x.MinAchievementsPerPosition).HasColumnName("min_achievements_per_position").HasColumnType("smallint");
        builder.Property(x => x.MaxAchievementsPerPosition).HasColumnName("max_achievements_per_position").HasColumnType("smallint");
        builder.Property(x => x.AchievementFormat).HasColumnName("achievement_format").HasMaxLength(10).IsRequired();
        builder.Property(x => x.RequireMetric).HasColumnName("require_metric").IsRequired();
        builder.Property(x => x.HighlightTechnologyIds).HasColumnName("highlight_technology_ids").HasColumnType("jsonb").IsRequired()
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<Guid>>(v, (JsonSerializerOptions?)null) ?? new List<Guid>(),
                new ValueComparer<IReadOnlyList<Guid>>((a, b) => a!.SequenceEqual(b!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()));
        builder.Property(x => x.Instructions).HasColumnName("instructions").HasMaxLength(4000);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
