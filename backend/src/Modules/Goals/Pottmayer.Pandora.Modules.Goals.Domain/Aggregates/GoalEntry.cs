using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

/// <summary>One value logged on a goal for a day (goa003). The goal validates the value first (<see cref="Goal.EntryValue"/>).</summary>
public sealed class GoalEntry : AggregateRoot<Guid>
{
    public const int NoteMaxLength = 200;

    public Guid GoalId { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly OccurredOn { get; private set; }
    public TimeOnly? OccurredAt { get; private set; }
    public decimal Value { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private GoalEntry() { }

    public static GoalEntry Create(Guid goalId, Guid userId, DateOnly occurredOn, TimeOnly? occurredAt, decimal value, string? note, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), GoalId = goalId, UserId = userId, OccurredOn = occurredOn, OccurredAt = occurredAt,
            Value = value, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()[..Math.Min(note.Trim().Length, NoteMaxLength)],
            CreatedAt = timeProvider.GetUtcNow(),
        };
}
