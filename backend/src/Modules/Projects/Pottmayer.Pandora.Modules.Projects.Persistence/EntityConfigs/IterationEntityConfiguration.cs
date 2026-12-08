using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class IterationEntityConfiguration : IEntityTypeConfiguration<Iteration>
{
    public void Configure(EntityTypeBuilder<Iteration> builder)
    {
        builder.ToTable("prj010_iteration", ProjectsModule.Schema);
        builder.HasKey(i => i.Id).HasName("pk_prj010");

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(i => i.ParentId).HasColumnName("parent_id");
        builder.Property(i => i.Name).HasColumnName("name").HasMaxLength(60).IsRequired();
        builder.Property(i => i.StartDate).HasColumnName("start_date");
        builder.Property(i => i.EndDate).HasColumnName("end_date");
        builder.Property(i => i.Goal).HasColumnName("goal");
        builder.Property(i => i.State).HasColumnName("state").HasMaxLength(20).IsRequired();
        builder.Property(i => i.DaysOff).HasColumnName("days_off").HasColumnType("date[]").IsRequired();
        builder.Property(i => i.Position).HasColumnName("position").IsRequired();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();

        builder.Ignore(i => i.IsSprint);
        builder.Ignore(i => i.IsClosed);
        // Mapped so EF deletes a subtree children first.
        builder.HasOne<Iteration>().WithMany().HasForeignKey(i => i.ParentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(i => i.Capacity).WithOne().HasForeignKey(c => c.IterationId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Capacity).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
