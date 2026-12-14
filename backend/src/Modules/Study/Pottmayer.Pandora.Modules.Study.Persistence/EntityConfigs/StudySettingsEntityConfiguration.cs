using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class StudySettingsEntityConfiguration : IEntityTypeConfiguration<StudySettings>
{
    public void Configure(EntityTypeBuilder<StudySettings> builder)
    {
        builder.ToTable("stu007_settings", StudyModule.Schema);
        builder.HasKey(s => s.UserId).HasName("pk_stu007");

        builder.Property(s => s.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(s => s.ReminderEnabled).HasColumnName("reminder_enabled").IsRequired();
        builder.Property(s => s.ReminderTime).HasColumnName("reminder_time").IsRequired();
        builder.Property(s => s.DefaultNewCardsPerDay).HasColumnName("default_new_cards_per_day").IsRequired();
        builder.Property(s => s.DefaultReviewsPerDay).HasColumnName("default_reviews_per_day").IsRequired();
        builder.Property(s => s.LastRemindedAt).HasColumnName("last_reminded_at");
        builder.Property(s => s.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(s => s.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
