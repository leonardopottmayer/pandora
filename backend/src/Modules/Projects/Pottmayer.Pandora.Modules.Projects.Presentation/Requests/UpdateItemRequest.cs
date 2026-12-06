namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <summary>Every field of the item, as it should be after the save.</summary>
/// <param name="Version">The version the form was loaded with.</param>
public sealed record UpdateItemRequest(
    int Version, Guid ItemTypeId, Guid? ParentId, Guid StateId, string Title, string? Description, string? AcceptanceCriteria,
    short? Priority, Guid? AssigneeId, decimal? StoryPoints, decimal? OriginalWork, decimal? RemainingWork, decimal? CompletedWork,
    DateOnly? StartDate, DateOnly? DueDate, DateOnly? TargetDate, IReadOnlyList<string>? Tags);
