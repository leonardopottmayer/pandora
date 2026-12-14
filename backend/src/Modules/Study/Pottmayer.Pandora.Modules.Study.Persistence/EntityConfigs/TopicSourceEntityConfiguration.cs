using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Persistence.EntityConfigs;

internal sealed class TopicSourceEntityConfiguration : IEntityTypeConfiguration<TopicSource>
{
    public void Configure(EntityTypeBuilder<TopicSource> builder)
    {
        builder.ToTable("stu002_topic_source", StudyModule.Schema);
        builder.HasKey(s => s.Id).HasName("pk_stu002");
        builder.Ignore(s => s.NotesId);

        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.TopicId).HasColumnName("topic_id").IsRequired();
        builder.Property(s => s.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
        builder.Property(s => s.NotesFolderId).HasColumnName("notes_folder_id");
        builder.Property(s => s.NotesPageId).HasColumnName("notes_page_id");
        builder.Property(s => s.IncludeChildren).HasColumnName("include_children").IsRequired();
        builder.Property(s => s.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
