using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.EntityConfigs;

internal sealed class WorkItemEntityConfiguration : IEntityTypeConfiguration<WorkItem>
{
    public void Configure(EntityTypeBuilder<WorkItem> builder)
    {
        builder.ToTable("prj012_item", ProjectsModule.Schema);
        builder.HasKey(i => i.Id).HasName("pk_prj012");

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.ProjectId).HasColumnName("project_id").IsRequired();
        builder.Property(i => i.Number).HasColumnName("number").IsRequired();
        builder.Property(i => i.ItemTypeId).HasColumnName("item_type_id").IsRequired();
        builder.Property(i => i.ParentId).HasColumnName("parent_id");
        builder.Property(i => i.Title).HasColumnName("title").HasMaxLength(WorkItem.TitleMaxLength).IsRequired();
        builder.Property(i => i.Description).HasColumnName("description").HasColumnType("jsonb");
        builder.Property(i => i.AcceptanceCriteria).HasColumnName("acceptance_criteria").HasColumnType("jsonb");
        builder.Property(i => i.StateId).HasColumnName("state_id").IsRequired();
        // Mapped so EF moves an item out of a state before deleting the state (process editor).
        builder.HasOne<WorkflowState>().WithMany().HasForeignKey(i => i.StateId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(i => i.Reason).HasColumnName("reason").HasMaxLength(60);
        builder.Property(i => i.Priority).HasColumnName("priority");
        builder.Property(i => i.AssigneeId).HasColumnName("assignee_id");
        builder.Property(i => i.ReporterId).HasColumnName("reporter_id");
        builder.Property(i => i.StoryPoints).HasColumnName("story_points").HasPrecision(8, 2);
        builder.Property(i => i.OriginalWork).HasColumnName("original_work").HasPrecision(8, 2);
        builder.Property(i => i.RemainingWork).HasColumnName("remaining_work").HasPrecision(8, 2);
        builder.Property(i => i.CompletedWork).HasColumnName("completed_work").HasPrecision(8, 2);
        builder.Property(i => i.StartDate).HasColumnName("start_date");
        builder.Property(i => i.DueDate).HasColumnName("due_date");
        builder.Property(i => i.TargetDate).HasColumnName("target_date");
        builder.Property(i => i.Tags).HasColumnName("tags").HasColumnType("text[]").IsRequired();
        builder.Property(i => i.Rank).HasColumnName("rank").HasMaxLength(64).IsRequired();
        builder.Property(i => i.IterationId).HasColumnName("iteration_id");
        // Mapped so EF clears the items' iteration before deleting it.
        builder.HasOne<Iteration>().WithMany().HasForeignKey(i => i.IterationId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(i => i.AreaId).HasColumnName("area_id");
        builder.HasOne<Area>().WithMany().HasForeignKey(i => i.AreaId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(i => i.ReleaseId).HasColumnName("release_id");
        builder.HasOne<Release>().WithMany().HasForeignKey(i => i.ReleaseId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(i => i.Custom).HasColumnName("custom").HasColumnType("jsonb").IsRequired();
        builder.Property(i => i.Version).HasColumnName("version").IsConcurrencyToken().IsRequired();
        builder.Property(i => i.CreatedBy).HasColumnName("created_by").IsRequired();
        builder.Property(i => i.StateChangedAt).HasColumnName("state_changed_at").IsRequired();
        builder.Property(i => i.ClosedAt).HasColumnName("closed_at");
        builder.Property(i => i.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(i => i.UpdatedAt).HasColumnName("updated_at");
    }
}
