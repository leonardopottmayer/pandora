namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>
/// A sprint planned against its capacity: working days, each member's hours, the remaining work per assignee and
/// the story points of its requirement-level items.
/// </summary>
/// <param name="Items">The sprint's items by rank, removed ones left out.</param>
public sealed record SprintDto(
    IterationDto Iteration, int WorkingDays, IReadOnlyList<CapacityRowDto> Capacity, IReadOnlyList<PlannedRowDto> Planned,
    decimal TotalCapacityHours, decimal TotalRemainingWork, decimal TotalStoryPoints, IReadOnlyList<BacklogItemDto> Items);
