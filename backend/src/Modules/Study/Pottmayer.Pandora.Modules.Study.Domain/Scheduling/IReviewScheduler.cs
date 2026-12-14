using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

/// <summary>
/// A review method (spec §4.1), registered under its key. It only turns a card's state and a rating
/// into the next state; the review log is the truth, so any method can rebuild a card by replaying it.
/// </summary>
public interface IReviewScheduler
{
    string Key { get; }

    /// <summary>Stored per topic when the method is chosen.</summary>
    JsonObject DefaultParameters { get; }

    /// <summary>The state of a card that was never reviewed: due at <paramref name="now"/>.</summary>
    ScheduleState Initial(DateTimeOffset now, JsonObject parameters);

    ScheduleState Next(ScheduleState current, Rating rating, DateTimeOffset reviewedAt, JsonObject parameters);
}

/// <param name="Data">The method's own state, opaque to the rest of the module.</param>
public sealed record ScheduleState(DateTimeOffset DueAt, JsonObject Data);
