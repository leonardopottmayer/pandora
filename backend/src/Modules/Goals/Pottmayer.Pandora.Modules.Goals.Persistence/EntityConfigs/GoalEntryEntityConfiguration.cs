using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Goals.Persistence.EntityConfigs;

internal sealed class GoalEntryEntityConfiguration : IEntityTypeConfiguration<GoalEntry>
{
    public void Configure(EntityTypeBuilder<GoalEntry> builder)
    {
        builder.ToTable("goa003_entry", GoalsModule.Schema);

        builder.HasKey(e => e.Id).HasName("pk_goa003");

        builder.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(e => e.GoalId).HasColumnName("goal_id").IsRequired();
        builder.Property(e => e.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(e => e.OccurredOn).HasColumnName("occurred_on").IsRequired();
        builder.Property(e => e.OccurredAt).HasColumnName("occurred_at");
        builder.Property(e => e.Value).HasColumnName("value").HasPrecision(18, 4).IsRequired();
        builder.Property(e => e.Note).HasColumnName("note").HasMaxLength(GoalEntry.NoteMaxLength);
        builder.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
    }
}
