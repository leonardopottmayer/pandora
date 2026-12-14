using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class ReviewEntityConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("stu005_review", StudyModule.Schema);
        builder.HasKey(r => r.Id).HasName("pk_stu005");
        builder.Ignore(r => r.ParsedRating);

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(r => r.CardId).HasColumnName("card_id").IsRequired();
        builder.Property(r => r.ReviewedAt).HasColumnName("reviewed_at").IsRequired();
        builder.Property(r => r.Rating).HasColumnName("rating").HasMaxLength(10).IsRequired();
        builder.Property(r => r.GraderKey).HasColumnName("grader_key").HasMaxLength(40).IsRequired();
        builder.Property(r => r.Answer).HasColumnName("answer").HasMaxLength(Review.AnswerMaxLength);
        builder.Property(r => r.SuggestedRating).HasColumnName("suggested_rating").HasMaxLength(10);
        builder.Property(r => r.Feedback).HasColumnName("feedback");
        builder.Property(r => r.DurationMs).HasColumnName("duration_ms");
        builder.Property(r => r.SchedulerKey).HasColumnName("scheduler_key").HasMaxLength(40).IsRequired();
        builder.Property(r => r.DueBefore).HasColumnName("due_before").IsRequired();
        builder.Property(r => r.DueAfter).HasColumnName("due_after").IsRequired();
        builder.Property(r => r.UndoneAt).HasColumnName("undone_at");
    }
}
