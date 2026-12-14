using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class TopicEntityConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable("stu001_topic", StudyModule.Schema);
        builder.HasKey(t => t.Id).HasName("pk_stu001");

        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(t => t.ParentId).HasColumnName("parent_id");
        builder.Property(t => t.Name).HasColumnName("name").HasMaxLength(Topic.NameMaxLength).IsRequired();
        builder.Property(t => t.Description).HasColumnName("description").HasMaxLength(Topic.DescriptionMaxLength);
        builder.Property(t => t.Icon).HasColumnName("icon").HasMaxLength(50);
        builder.Property(t => t.Color).HasColumnName("color").HasMaxLength(20);
        builder.Property(t => t.SchedulerKey).HasColumnName("scheduler_key").HasMaxLength(40).IsRequired();
        builder.Property(t => t.SchedulerParams).HasColumnName("scheduler_params").HasColumnType("jsonb").IsRequired();
        builder.Property(t => t.NewCardsPerDay).HasColumnName("new_cards_per_day").IsRequired();
        builder.Property(t => t.ReviewsPerDay).HasColumnName("reviews_per_day").IsRequired();
        builder.Property(t => t.ArchivedAt).HasColumnName("archived_at");
        builder.Property(t => t.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(t => t.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
