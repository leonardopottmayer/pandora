using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

/// <summary>A card's derived schedule: the method's state plus the counters every method shares.</summary>
public sealed record ScheduleProgress(ScheduleState State, int Reps, int Lapses, DateTimeOffset? LastReviewedAt)
{
    public static ScheduleProgress Start(IReviewScheduler scheduler, JsonObject parameters, DateTimeOffset at) =>
        new(scheduler.Initial(at, parameters), 0, 0, null);

    /// <summary>One answer. The live path and the replay both go through here, so they cannot drift apart.</summary>
    public ScheduleProgress Apply(IReviewScheduler scheduler, JsonObject parameters, Rating rating, DateTimeOffset reviewedAt) =>
        new(scheduler.Next(State, rating, reviewedAt, parameters),
            Reps + 1,
            Lapses + (rating == Rating.Again && Reps > 0 ? 1 : 0),
            reviewedAt);

    /// <summary>Rebuilds a card from its log (oldest first, undone answers already left out).</summary>
    public static ScheduleProgress Replay(
        IReviewScheduler scheduler, JsonObject parameters, DateTimeOffset start, IEnumerable<(Rating Rating, DateTimeOffset At)> answers) =>
        answers.Aggregate(Start(scheduler, parameters, start), (p, a) => p.Apply(scheduler, parameters, a.Rating, a.At));
}
