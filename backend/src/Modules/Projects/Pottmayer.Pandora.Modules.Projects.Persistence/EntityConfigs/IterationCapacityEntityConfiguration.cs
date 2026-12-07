using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class IterationCapacityEntityConfiguration : IEntityTypeConfiguration<IterationCapacity>
{
    public void Configure(EntityTypeBuilder<IterationCapacity> builder)
    {
        builder.ToTable("prj021_capacity", ProjectsModule.Schema);
        builder.HasKey(c => new { c.IterationId, c.UserId }).HasName("pk_prj021");

        builder.Property(c => c.IterationId).HasColumnName("iteration_id").ValueGeneratedNever();
        builder.Property(c => c.UserId).HasColumnName("user_id").ValueGeneratedNever();
        builder.Property(c => c.HoursPerDay).HasColumnName("hours_per_day").HasPrecision(4, 2).IsRequired();
        builder.Property(c => c.DaysOff).HasColumnName("days_off").HasColumnType("date[]").IsRequired();
    }
}
