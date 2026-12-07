using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.BulkEditItems;

/// <summary>What a bulk edit sets on every item; null leaves a field as each item has it.</summary>
/// <param name="StateId">A state of the items' type (so the items share a type), reached through the workflow.</param>
/// <param name="ParentKey">The new parent's key, such as PAN-3.</param>
/// <param name="Custom">Custom field values by field id; every item's type must have the field.</param>
public sealed record BulkChanges(
    Guid? StateId = null, string? Reason = null, Guid? AssigneeId = null, Guid? IterationId = null, Guid? AreaId = null,
    Guid? ReleaseId = null, short? Priority = null, string? ParentKey = null, IReadOnlyList<string>? AddTags = null,
    IReadOnlyList<string>? RemoveTags = null, IReadOnlyDictionary<Guid, JsonElement>? Custom = null);
