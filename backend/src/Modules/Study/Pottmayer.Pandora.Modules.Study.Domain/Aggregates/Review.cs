using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>One answer (stu005), append-only: only <see cref="UndoneAt"/> ever changes. Replays skip undone rows.</summary>
public sealed class Review : AggregateRoot<Guid>
{
    public const int AnswerMaxLength = 4000;

    public Guid UserId { get; private set; }
    public Guid CardId { get; private set; }
    public DateTimeOffset ReviewedAt { get; private set; }
    public string Rating { get; private set; } = string.Empty;
    public string GraderKey { get; private set; } = string.Empty;
    public string? Answer { get; private set; }
    public string? SuggestedRating { get; private set; }
    public string? Feedback { get; private set; }
    public int? DurationMs { get; private set; }
    public string SchedulerKey { get; private set; } = string.Empty;
    public DateTimeOffset DueBefore { get; private set; }
    public DateTimeOffset DueAfter { get; private set; }
    public DateTimeOffset? UndoneAt { get; private set; }

    private Review() { }

    public static Review Create(
        Guid userId, Guid cardId, DateTimeOffset reviewedAt, Rating rating, string graderKey, string? answer, Rating? suggested,
        string? feedback, int? durationMs, string schedulerKey, DateTimeOffset dueBefore, DateTimeOffset dueAfter) =>
        new()
        {
            Id = Guid.CreateVersion7(), UserId = userId, CardId = cardId, ReviewedAt = reviewedAt, Rating = rating.ToKey(),
            GraderKey = graderKey, Answer = string.IsNullOrEmpty(answer) ? null : answer[..Math.Min(answer.Length, AnswerMaxLength)],
            SuggestedRating = suggested?.ToKey(), Feedback = feedback, DurationMs = durationMs is < 0 ? null : durationMs,
            SchedulerKey = schedulerKey, DueBefore = dueBefore, DueAfter = dueAfter,
        };

    public void Undo(DateTimeOffset at) => UndoneAt = at;

    public Rating ParsedRating => RatingKeys.Parse(Rating);
}
