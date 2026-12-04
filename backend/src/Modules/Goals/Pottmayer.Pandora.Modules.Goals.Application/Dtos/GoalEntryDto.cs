using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Goals.Application.Dtos;

public sealed record GoalEntryDto(Guid Id, Guid GoalId, DateOnly OccurredOn, TimeOnly? OccurredAt, decimal Value, string? Note, DateTimeOffset CreatedAt)
{
    public static GoalEntryDto From(GoalEntry e) => new(e.Id, e.GoalId, e.OccurredOn, e.OccurredAt, e.Value, e.Note, e.CreatedAt);
}
