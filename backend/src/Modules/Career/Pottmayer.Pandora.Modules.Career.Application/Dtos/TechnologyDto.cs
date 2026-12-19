namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <param name="Months">The union of the linked positions' and projects' periods (spec §5); log entries add no time.</param>
/// <param name="PositionIds">Where it was used.</param>
/// <param name="LogEntries">How many log entries mention it.</param>
public sealed record TechnologyDto(
    Guid Id, string Name, string Category, int Months, IReadOnlyList<Guid> PositionIds, IReadOnlyList<Guid> ProjectIds, int LogEntries);
