using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <summary>Every field of the item, as it should be after the save.</summary>
/// <param name="Custom">Custom field values by field id (see the type's fields in the project detail).</param>
/// <param name="Version">The version the form was loaded with.</param>
/// <param name="IterationId">Null puts the item back in the backlog; a new iteration must not be closed.</param>
/// <param name="AreaId">An area of the project; null leaves the item without one.</param>
/// <param name="ReleaseId">A release of the project; null leaves the item without one.</param>
public sealed record UpdateItemRequest(
    int Version, Guid ItemTypeId, Guid? ParentId, Guid StateId, string Title, string? Description, string? AcceptanceCriteria,
    short? Priority, Guid? AssigneeId, decimal? StoryPoints, decimal? OriginalWork, decimal? RemainingWork, decimal? CompletedWork,
    DateOnly? StartDate, DateOnly? DueDate, DateOnly? TargetDate, IReadOnlyList<string>? Tags, string? Reason = null,
    IReadOnlyDictionary<Guid, JsonElement>? Custom = null, Guid? IterationId = null, Guid? AreaId = null, Guid? ReleaseId = null);
