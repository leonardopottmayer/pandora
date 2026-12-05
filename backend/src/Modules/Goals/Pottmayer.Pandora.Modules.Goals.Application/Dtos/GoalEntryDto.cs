using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Goals.Application.Dtos;

/// <param name="Computed">A day's Finances figure of a goal with a source (G2): read-only, its id is throwaway.</param>
public sealed record GoalEntryDto(
    Guid Id, Guid GoalId, DateOnly OccurredOn, TimeOnly? OccurredAt, decimal Value, string? Note, DateTimeOffset CreatedAt, bool Computed = false)
{
    public static GoalEntryDto From(GoalEntry e) => new(e.Id, e.GoalId, e.OccurredOn, e.OccurredAt, e.Value, e.Note, e.CreatedAt);

    public static GoalEntryDto FromFinances(Guid goalId, DateOnly day, decimal value) =>
        new(Guid.NewGuid(), goalId, day, null, value, null, new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), true);
}
