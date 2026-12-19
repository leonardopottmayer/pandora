using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class DocumentEntityConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("car015_document", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car015");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(10).IsRequired();
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Note).HasColumnName("note").HasMaxLength(2000);
        builder.Property(x => x.Target).HasColumnName("target").HasMaxLength(8000);
        builder.Property(x => x.TemplateKey).HasColumnName("template_key").HasMaxLength(30);
        builder.Property(x => x.Language).HasColumnName("language").HasMaxLength(10).IsRequired();
        builder.Property(x => x.Rules).HasColumnName("rules").HasColumnType("jsonb");
        builder.Property(x => x.RuleProfileId).HasColumnName("rule_profile_id");
        builder.Property(x => x.Content).HasColumnName("content").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.Origin).HasColumnName("origin").HasMaxLength(10).IsRequired();
        builder.Property(x => x.CopiedFromId).HasColumnName("copied_from_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        builder.HasOne<RuleProfile>().WithMany().HasForeignKey(x => x.RuleProfileId)
            .HasConstraintName("fk_car015_rule_profile_id").OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Document>().WithMany().HasForeignKey(x => x.CopiedFromId)
            .HasConstraintName("fk_car015_copied_from_id").OnDelete(DeleteBehavior.SetNull);
    }
}
