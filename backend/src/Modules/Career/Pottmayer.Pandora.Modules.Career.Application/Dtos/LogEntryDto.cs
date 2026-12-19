using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

public sealed record LogEntryDto(
    Guid Id, DateOnly OccurredOn, string Kind, string Text, Guid? PositionId, Guid? ProjectId, IReadOnlyList<Guid> TechnologyIds,
    DateTimeOffset CreatedAt)
{
    public static LogEntryDto From(LogEntry e, IReadOnlyList<Guid> technologyIds) =>
        new(e.Id, e.OccurredOn, e.Kind, e.Text, e.PositionId, e.ProjectId, technologyIds, e.CreatedAt);
}
