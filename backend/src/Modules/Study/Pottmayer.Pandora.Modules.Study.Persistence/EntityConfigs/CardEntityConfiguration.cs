using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class CardEntityConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.ToTable("stu003_card", StudyModule.Schema);
        builder.HasKey(c => c.Id).HasName("pk_stu003");

        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(c => c.TopicId).HasColumnName("topic_id").IsRequired();
        builder.Property(c => c.Kind).HasColumnName("kind").HasMaxLength(40).IsRequired();
        builder.Property(c => c.GraderKey).HasColumnName("grader_key").HasMaxLength(40);
        builder.Property(c => c.Content).HasColumnName("content").HasColumnType("jsonb").IsRequired();
        builder.Property(c => c.Origin).HasColumnName("origin").HasMaxLength(20).IsRequired();
        builder.Property(c => c.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
        builder.Property(c => c.SourcePageId).HasColumnName("source_page_id");
        builder.Property(c => c.SourcePageVersion).HasColumnName("source_page_version");
        builder.Property(c => c.SourceBlockIds).HasColumnName("source_block_ids").HasColumnType("jsonb");
        builder.Property(c => c.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(c => c.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
