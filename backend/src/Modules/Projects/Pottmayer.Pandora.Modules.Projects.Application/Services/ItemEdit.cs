using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// An item as it should be after a save: every field, as the form sends it, or the current values with a bulk edit's
/// changes applied.
/// </summary>
/// <param name="Reason">With the state unchanged, null keeps the current one.</param>
/// <param name="Custom">Custom field values by field id, applied over the current ones; a null value clears a field.</param>
public sealed record ItemEdit(
    Guid ItemTypeId, Guid? ParentId, Guid StateId, WorkItemFields Fields, string? Reason,
    IReadOnlyDictionary<Guid, JsonElement>? Custom, Guid? IterationId, Guid? AreaId, Guid? ReleaseId);
