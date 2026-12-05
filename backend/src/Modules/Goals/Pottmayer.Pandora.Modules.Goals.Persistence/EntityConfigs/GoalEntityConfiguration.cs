using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Goals.Persistence.EntityConfigs;

internal sealed class GoalEntityConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("goa001_goal", GoalsModule.Schema);

        builder.HasKey(g => g.Id).HasName("pk_goa001");

        builder.Property(g => g.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(g => g.UserId).HasColumnName("user_id").IsRequired();
        builder.Property(g => g.Name).HasColumnName("name").HasMaxLength(Goal.NameMaxLength).IsRequired();
        builder.Property(g => g.Kind).HasColumnName("kind").HasConversion(v => v.Value, v => GoalKind.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(g => g.Shape).HasColumnName("shape").HasConversion(v => v.Value, v => GoalShape.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(g => g.Rule).HasColumnName("rule").HasConversion(v => v.Value, v => GoalRule.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(g => g.Period).HasColumnName("period")
            .HasConversion(v => v == null ? null : v.Value, v => v == null ? null : GoalPeriod.FromValue(v)).HasMaxLength(20);
        builder.Property(g => g.Unit).HasColumnName("unit").HasMaxLength(Goal.UnitMaxLength);
        builder.Property(g => g.Color).HasColumnName("color").HasMaxLength(7).IsFixedLength();
        builder.Property(g => g.Icon).HasColumnName("icon").HasMaxLength(Goal.IconMaxLength);
        builder.Property(g => g.Weekdays).HasColumnName("weekdays").IsRequired();
        builder.Property(g => g.Pace).HasColumnName("pace").IsRequired();
        builder.Property(g => g.Display).HasColumnName("display").HasConversion(v => v.Value, v => GoalDisplay.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(g => g.Source).HasColumnName("source").HasConversion(v => v.Value, v => GoalSource.FromValue(v)).HasMaxLength(20).IsRequired();
        builder.Property(g => g.SourceRef).HasColumnName("source_ref");
        builder.Property(g => g.Currency).HasColumnName("currency").HasMaxLength(3).IsFixedLength();
        builder.Property(g => g.StartsOn).HasColumnName("starts_on").IsRequired();
        builder.Property(g => g.Deadline).HasColumnName("deadline");
        builder.Property(g => g.ReminderTimes).HasColumnName("reminder_times").IsRequired();
        builder.Property(g => g.QuickValues).HasColumnName("quick_values").HasColumnType("numeric(18,4)[]").IsRequired();
        builder.Property(g => g.LastRemindedAt).HasColumnName("last_reminded_at");
        builder.Property(g => g.ArchivedAt).HasColumnName("archived_at");
        builder.Property(g => g.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(g => g.UpdatedAt).HasColumnName("updated_at");

        builder.HasMany(g => g.Targets).WithOne().HasForeignKey(t => t.GoalId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(g => g.Targets).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class GoalTargetEntityConfiguration : IEntityTypeConfiguration<GoalTarget>
{
    public void Configure(EntityTypeBuilder<GoalTarget> builder)
    {
        builder.ToTable("goa002_goal_target", GoalsModule.Schema);

        builder.HasKey(t => t.Id).HasName("pk_goa002");

        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.GoalId).HasColumnName("goal_id").IsRequired();
        builder.Property(t => t.StartsOn).HasColumnName("starts_on").IsRequired();
        builder.Property(t => t.Target).HasColumnName("target").HasPrecision(18, 4).IsRequired();
        builder.Property(t => t.TargetMax).HasColumnName("target_max").HasPrecision(18, 4);

        // Known to EF so a replaced target is deleted before its successor is inserted.
        builder.HasIndex(t => new { t.GoalId, t.StartsOn }).IsUnique().HasDatabaseName("uq_goa002_goal_starts_on");
    }
}
