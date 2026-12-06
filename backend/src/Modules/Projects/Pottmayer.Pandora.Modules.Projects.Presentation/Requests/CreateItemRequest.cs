namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Description">A block document as JSON (<c>{ "version": 1, "blocks": [...] }</c>).</param>
/// <param name="StateId">Null starts the item in its type's first state.</param>
public sealed record CreateItemRequest(
    Guid ItemTypeId, Guid? ParentId, Guid? StateId, string Title, string? Description, string? AcceptanceCriteria, short? Priority,
    Guid? AssigneeId, decimal? StoryPoints, decimal? OriginalWork, decimal? RemainingWork, decimal? CompletedWork,
    DateOnly? StartDate, DateOnly? DueDate, DateOnly? TargetDate, IReadOnlyList<string>? Tags);
