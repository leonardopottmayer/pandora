using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>
/// A work item in full. Description and acceptance criteria come as block documents (for the editor) and as plain
/// text (for agents and previews).
/// </summary>
/// <param name="Reason">Why the item got to its state, one of the transition's reasons.</param>
/// <param name="Custom">The custom field values, a JSON object keyed by field id.</param>
/// <param name="Rank">The item's place in the backlogs; sort ordinally.</param>
/// <param name="IterationId">The iteration the item is planned in; null is the backlog.</param>
/// <param name="AreaId">The item's area; null is none.</param>
/// <param name="ReleaseId">The release the item ships in; null is none.</param>
public sealed record WorkItemDto(
    Guid Id, string Key, Guid ProjectId, int Number, Guid ItemTypeId, Guid? ParentId, string? ParentKey, string Title,
    string? Description, string DescriptionText, string? AcceptanceCriteria, string AcceptanceCriteriaText, Guid StateId, string? Reason,
    short? Priority, Guid? AssigneeId, Guid? ReporterId, decimal? StoryPoints, decimal? OriginalWork, decimal? RemainingWork,
    decimal? CompletedWork, DateOnly? StartDate, DateOnly? DueDate, DateOnly? TargetDate, IReadOnlyList<string> Tags,
    JsonElement Custom, int Version, Guid CreatedBy, DateTimeOffset StateChangedAt, DateTimeOffset? ClosedAt, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt,
    string Rank, Guid? IterationId, Guid? AreaId, Guid? ReleaseId)
{
    public static WorkItemDto From(WorkItem i, string projectKey, int? parentNumber) =>
        new(i.Id, $"{projectKey}-{i.Number}", i.ProjectId, i.Number, i.ItemTypeId, i.ParentId,
            parentNumber is { } n ? $"{projectKey}-{n}" : null, i.Title, i.Description, RichText.ToText(i.Description),
            i.AcceptanceCriteria, RichText.ToText(i.AcceptanceCriteria), i.StateId, i.Reason, i.Priority, i.AssigneeId, i.ReporterId,
            i.StoryPoints, i.OriginalWork, i.RemainingWork, i.CompletedWork, i.StartDate, i.DueDate, i.TargetDate, i.Tags,
            JsonSerializer.Deserialize<JsonElement>(i.Custom), i.Version, i.CreatedBy, i.StateChangedAt, i.ClosedAt, i.CreatedAt, i.UpdatedAt,
            i.Rank, i.IterationId, i.AreaId, i.ReleaseId);
}
