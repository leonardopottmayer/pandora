using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class SourcePageEntityConfiguration : IEntityTypeConfiguration<SourcePage>
{
    public void Configure(EntityTypeBuilder<SourcePage> builder)
    {
        builder.ToTable("stu006_source_page", StudyModule.Schema);
        builder.HasKey(p => new { p.TopicId, p.PageId }).HasName("pk_stu006");

        builder.Property(p => p.TopicId).HasColumnName("topic_id").ValueGeneratedNever();
        builder.Property(p => p.PageId).HasColumnName("page_id").ValueGeneratedNever();
        builder.Property(p => p.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(p => p.VersionSeen).HasColumnName("version_seen").IsRequired();
        builder.Property(p => p.LastGeneratedAt).HasColumnName("last_generated_at");
    }
}
