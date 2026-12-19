using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class AchievementEntityConfiguration : IEntityTypeConfiguration<Achievement>
{
    public void Configure(EntityTypeBuilder<Achievement> builder)
    {
        builder.ToTable("car009_achievement", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car009");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.PositionId).HasColumnName("position_id");
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Format).HasColumnName("format").HasMaxLength(10).IsRequired();
        builder.Property(x => x.Situation).HasColumnName("situation").HasMaxLength(Achievement.TextMaxLength);
        builder.Property(x => x.Task).HasColumnName("task").HasMaxLength(Achievement.TextMaxLength);
        builder.Property(x => x.Action).HasColumnName("action").HasMaxLength(Achievement.TextMaxLength);
        builder.Property(x => x.Result).HasColumnName("result").HasMaxLength(Achievement.TextMaxLength);
        builder.Property(x => x.Metric).HasColumnName("metric").HasMaxLength(200);
        builder.Property(x => x.Text).HasColumnName("text").HasMaxLength(Achievement.TextMaxLength).IsRequired();
        builder.Property(x => x.Language).HasColumnName("language").HasMaxLength(10).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}

internal sealed class AchievementSourceEntityConfiguration : IEntityTypeConfiguration<AchievementSource>
{
    public void Configure(EntityTypeBuilder<AchievementSource> builder)
    {
        builder.ToTable("car010_achievement_source", CareerModule.Schema);
        builder.HasKey(x => new { x.AchievementId, x.LogEntryId }).HasName("pk_car010");

        builder.Property(x => x.AchievementId).HasColumnName("achievement_id");
        builder.Property(x => x.LogEntryId).HasColumnName("log_entry_id");

        // Declared so EF orders the inserts; the database cascades from both sides.
        builder.HasOne<Achievement>().WithMany().HasForeignKey(x => x.AchievementId)
            .HasConstraintName("fk_car010_achievement_id").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LogEntry>().WithMany().HasForeignKey(x => x.LogEntryId)
            .HasConstraintName("fk_car010_log_entry_id").OnDelete(DeleteBehavior.Cascade);
    }
}
