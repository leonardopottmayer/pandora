using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Tests;

internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Test-only second method: a fixed ladder of days (again resets), to prove methods can be switched.</summary>
internal sealed class LadderScheduler : IReviewScheduler
{
    private static readonly int[] Days = [1, 3, 7, 14, 30, 60];

    public string Key => "ladder";
    public JsonObject DefaultParameters => [];

    public ScheduleState Initial(DateTimeOffset now, JsonObject parameters) => new(now, new JsonObject { ["step"] = -1 });

    public ScheduleState Next(ScheduleState current, Rating rating, DateTimeOffset reviewedAt, JsonObject parameters)
    {
        var step = rating == Rating.Again ? 0 : Math.Min(current.Data["step"]!.GetValue<int>() + 1, Days.Length - 1);
        return new ScheduleState(reviewedAt.AddDays(Days[step]), new JsonObject { ["step"] = step });
    }
}
