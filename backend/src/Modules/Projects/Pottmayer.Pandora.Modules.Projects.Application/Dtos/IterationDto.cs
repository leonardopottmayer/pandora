namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A node of the iteration tree with its children; an iteration with both dates is a sprint.</summary>
/// <param name="State">planned, active or closed.</param>
/// <param name="DaysOff">The team's days off.</param>
/// <param name="Path">The names from the top down, such as <c>2026 › Q4 › Sprint 23</c>.</param>
public sealed record IterationDto(
    Guid Id, Guid? ParentId, string Name, DateOnly? StartDate, DateOnly? EndDate, string? Goal, string State,
    IReadOnlyList<DateOnly> DaysOff, int Position, string Path, bool IsSprint, IReadOnlyList<IterationDto> Children);
