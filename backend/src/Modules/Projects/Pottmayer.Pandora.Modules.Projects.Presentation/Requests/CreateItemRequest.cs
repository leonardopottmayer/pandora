using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Custom">Custom field values by field id (see the type's fields in the project detail).</param>
/// <param name="Description">A block document as JSON (<c>{ "version": 1, "blocks": [...] }</c>).</param>
/// <param name="StateId">Null starts the item in its type's first state.</param>
/// <param name="IterationId">An iteration of the project that is not closed; null leaves the item in the backlog.</param>
/// <param name="AreaId">An area of the project; null leaves the item without one.</param>
/// <param name="ReleaseId">A release of the project; null leaves the item without one.</param>
public sealed record CreateItemRequest(
    Guid ItemTypeId, Guid? ParentId, Guid? StateId, string Title, string? Description, string? AcceptanceCriteria, short? Priority,
    Guid? AssigneeId, decimal? StoryPoints, decimal? OriginalWork, decimal? RemainingWork, decimal? CompletedWork,
    DateOnly? StartDate, DateOnly? DueDate, DateOnly? TargetDate, IReadOnlyList<string>? Tags, string? Reason = null,
    IReadOnlyDictionary<Guid, JsonElement>? Custom = null, Guid? IterationId = null, Guid? AreaId = null, Guid? ReleaseId = null);
