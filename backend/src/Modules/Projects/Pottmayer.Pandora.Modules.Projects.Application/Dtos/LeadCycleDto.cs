namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>Lead and cycle time of the items completed in a range, newest first (at most 1000).</summary>
/// <param name="Lead">Null when no item was completed in the range.</param>
/// <param name="Cycle">Null when no item has a cycle time.</param>
public sealed record LeadCycleDto(IReadOnlyList<LeadCycleItemDto> Items, PercentilesDto? Lead, PercentilesDto? Cycle);
