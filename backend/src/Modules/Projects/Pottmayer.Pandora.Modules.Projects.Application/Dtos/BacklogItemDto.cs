using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>An item as a row of a backlog or a sprint.</summary>
public sealed record BacklogItemDto(
    Guid Id, string Key, string Title, Guid ItemTypeId, Guid StateId, string Rank, Guid? IterationId, Guid? AssigneeId,
    decimal? StoryPoints, decimal? RemainingWork, Guid? ParentId, string? ParentKey, int Version)
{
    /// <param name="numbers">The item numbers of the parents, by id.</param>
    public static BacklogItemDto From(WorkItem i, string projectKey, IReadOnlyDictionary<Guid, int> numbers) =>
        new(i.Id, $"{projectKey}-{i.Number}", i.Title, i.ItemTypeId, i.StateId, i.Rank, i.IterationId, i.AssigneeId, i.StoryPoints,
            i.RemainingWork, i.ParentId, i.ParentId is { } p && numbers.TryGetValue(p, out var n) ? $"{projectKey}-{n}" : null, i.Version);
}
