using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Persistence.EntityConfigs;

internal sealed class TechnologyLinkEntityConfiguration : IEntityTypeConfiguration<TechnologyLink>
{
    public void Configure(EntityTypeBuilder<TechnologyLink> builder)
    {
        builder.ToTable("car007_technology_link", CareerModule.Schema);
        builder.HasKey(x => x.Id).HasName("pk_car007");
        builder.Ignore(x => x.OwnerId);

        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.TechnologyId).HasColumnName("technology_id").IsRequired();
        builder.Property(x => x.PositionId).HasColumnName("position_id");
        builder.Property(x => x.ProjectId).HasColumnName("project_id");
        builder.Property(x => x.LogEntryId).HasColumnName("log_entry_id");
        builder.Property(x => x.AchievementId).HasColumnName("achievement_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

        // Declared so EF orders the inserts and deletes; the database cascades (no navigation is needed).
        builder.HasOne<Technology>().WithMany().HasForeignKey(x => x.TechnologyId)
            .HasConstraintName("fk_car007_technology_id").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Position>().WithMany().HasForeignKey(x => x.PositionId)
            .HasConstraintName("fk_car007_position_id").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId)
            .HasConstraintName("fk_car007_project_id").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<LogEntry>().WithMany().HasForeignKey(x => x.LogEntryId)
            .HasConstraintName("fk_car007_log_entry_id").OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Achievement>().WithMany().HasForeignKey(x => x.AchievementId)
            .HasConstraintName("fk_car007_achievement_id").OnDelete(DeleteBehavior.Cascade);
    }
}
