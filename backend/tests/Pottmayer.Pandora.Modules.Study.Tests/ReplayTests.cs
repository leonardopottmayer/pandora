using Xunit;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class ReplayTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly (Rating, DateTimeOffset)[] Log =
    [
        (Rating.Good, T0), (Rating.Good, T0.AddDays(2)), (Rating.Again, T0.AddDays(9)),
        (Rating.Hard, T0.AddDays(9).AddMinutes(12)), (Rating.Easy, T0.AddDays(11)),
    ];

    [Fact]
    public void Replaying_the_log_gives_the_state_of_the_live_path()
    {
        var fsrs = new FsrsScheduler();
        var p = fsrs.DefaultParameters;
        var live = ScheduleProgress.Start(fsrs, p, T0);
        foreach (var (rating, at) in Log) live = live.Apply(fsrs, p, rating, at);

        var replayed = ScheduleProgress.Replay(fsrs, p, T0, Log);

        Assert.Equal(live.State.DueAt, replayed.State.DueAt);
        Assert.Equal(live.State.Data.ToJsonString(), replayed.State.Data.ToJsonString());
        Assert.Equal((5, 1), (replayed.Reps, replayed.Lapses));
        Assert.Equal(Log[^1].Item2, replayed.LastReviewedAt);
    }

    [Fact]
    public void Switching_to_another_method_and_back_loses_nothing()
    {
        var fsrs = new FsrsScheduler();
        var ladder = new LadderScheduler();
        var before = ScheduleProgress.Replay(fsrs, fsrs.DefaultParameters, T0, Log);

        var onLadder = ScheduleProgress.Replay(ladder, ladder.DefaultParameters, T0, Log);
        var back = ScheduleProgress.Replay(fsrs, fsrs.DefaultParameters, T0, Log);

        Assert.Equal(Log[^1].Item2.AddDays(7), onLadder.State.DueAt); // again reset the ladder to 1 day, hard and easy climbed to 3 and 7
        Assert.Equal(before.State.DueAt, back.State.DueAt);
        Assert.Equal(before.State.Data.ToJsonString(), back.State.Data.ToJsonString());
    }
}
