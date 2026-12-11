using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class TransitionEntityConfiguration : IEntityTypeConfiguration<Transition>
{
    public void Configure(EntityTypeBuilder<Transition> builder)
    {
        builder.ToTable("prj006_transition", ProjectsModule.Schema);
        builder.HasKey(t => new { t.FromStateId, t.ToStateId }).HasName("pk_prj006");

        builder.Property(t => t.ItemTypeId).HasColumnName("item_type_id").IsRequired();
        builder.Property(t => t.FromStateId).HasColumnName("from_state_id").IsRequired();
        builder.Property(t => t.ToStateId).HasColumnName("to_state_id").IsRequired();
        builder.Property(t => t.Reasons).HasColumnName("reasons").HasColumnType("text[]").IsRequired();

        // Mapped so EF deletes a transition before the state it joins (the database cascades too).
        builder.HasOne<WorkflowState>().WithMany().HasForeignKey(t => t.FromStateId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<WorkflowState>().WithMany().HasForeignKey(t => t.ToStateId).OnDelete(DeleteBehavior.Cascade);
    }
}
