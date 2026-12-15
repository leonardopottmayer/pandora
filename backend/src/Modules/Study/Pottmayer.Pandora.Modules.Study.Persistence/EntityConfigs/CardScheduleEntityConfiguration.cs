using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class CardScheduleEntityConfiguration : IEntityTypeConfiguration<CardSchedule>
{
    public void Configure(EntityTypeBuilder<CardSchedule> builder)
    {
        builder.ToTable("stu004_card_schedule", StudyModule.Schema);
        builder.HasKey(s => new { s.CardId, s.SchedulerKey }).HasName("pk_stu004");

        builder.Property(s => s.CardId).HasColumnName("card_id").ValueGeneratedNever();
        builder.Property(s => s.SchedulerKey).HasColumnName("scheduler_key").HasMaxLength(40).IsRequired();
        builder.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(s => s.DueAt).HasColumnName("due_at").IsRequired();
        builder.Property(s => s.Data).HasColumnName("data").HasColumnType("jsonb").IsRequired();
        builder.Property(s => s.Reps).HasColumnName("reps").IsRequired();
        builder.Property(s => s.Lapses).HasColumnName("lapses").IsRequired();
        builder.Property(s => s.LastReviewedAt).HasColumnName("last_reviewed_at");
    }
}
