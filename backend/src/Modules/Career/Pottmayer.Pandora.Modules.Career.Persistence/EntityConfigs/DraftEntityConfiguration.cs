using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class DraftEntityConfiguration : IEntityTypeConfiguration<Draft>
{
    public void Configure(EntityTypeBuilder<Draft> builder)
    {
        builder.ToTable("car013_draft", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car013");

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(20).IsRequired();
        builder.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.Ref).HasColumnName("ref").HasMaxLength(Draft.RefMaxLength);
        builder.Property(x => x.ImportId).HasColumnName("import_id");
        builder.Property(x => x.Origin).HasColumnName("origin").HasMaxLength(10).IsRequired();
        builder.Property(x => x.MatchId).HasColumnName("match_id");
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(10).IsRequired();
        builder.Property(x => x.ResultId).HasColumnName("result_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        builder.Ignore(x => x.IsPending);
    }
}
