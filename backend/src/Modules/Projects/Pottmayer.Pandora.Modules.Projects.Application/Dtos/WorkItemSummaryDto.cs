using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>An item in a list or tree: no rich text.</summary>
public sealed record WorkItemSummaryDto(
    Guid Id, string Key, int Number, Guid ItemTypeId, Guid? ParentId, string Title, Guid StateId, short? Priority,
    Guid? AssigneeId, decimal? StoryPoints, decimal? RemainingWork, DateOnly? DueDate, IReadOnlyList<string> Tags,
    DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt, Guid? IterationId)
{
    public static WorkItemSummaryDto From(WorkItem i, string projectKey) =>
        new(i.Id, $"{projectKey}-{i.Number}", i.Number, i.ItemTypeId, i.ParentId, i.Title, i.StateId, i.Priority, i.AssigneeId,
            i.StoryPoints, i.RemainingWork, i.DueDate, i.Tags, i.CreatedAt, i.UpdatedAt, i.IterationId);
}
