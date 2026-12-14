using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

/// <summary>A card's schedule under one method (stu004): derived from the review log, rebuilt by replay.</summary>
public sealed class CardSchedule
{
    public Guid CardId { get; private set; }
    public string SchedulerKey { get; private set; } = string.Empty;
    public Guid UserId { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public string Data { get; private set; } = "{}";
    public int Reps { get; private set; }
    public int Lapses { get; private set; }
    public DateTimeOffset? LastReviewedAt { get; private set; }

    /// <summary>How long an interval has to be for the card to count as known (Anki's "mature"), for any method.</summary>
    public static readonly TimeSpan MatureInterval = TimeSpan.FromDays(21);

    public bool IsMature => Reps > 0 && LastReviewedAt is { } last && DueAt - last >= MatureInterval;

    private CardSchedule() { }

    public static CardSchedule Create(Guid cardId, Guid userId, string schedulerKey, ScheduleProgress progress)
    {
        var schedule = new CardSchedule { CardId = cardId, UserId = userId, SchedulerKey = schedulerKey };
        schedule.Set(progress);
        return schedule;
    }

    public void Set(ScheduleProgress progress)
    {
        DueAt = progress.State.DueAt;
        Data = progress.State.Data.ToJsonString();
        Reps = progress.Reps;
        Lapses = progress.Lapses;
        LastReviewedAt = progress.LastReviewedAt;
    }

    public ScheduleProgress Progress() =>
        new(new ScheduleState(DueAt, JsonNode.Parse(Data)!.AsObject()), Reps, Lapses, LastReviewedAt);
}
