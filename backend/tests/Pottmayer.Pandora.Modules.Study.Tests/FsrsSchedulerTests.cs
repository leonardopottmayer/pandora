using Xunit;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class FsrsSchedulerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly FsrsScheduler fsrs = new();

    private ScheduleState First(Rating rating) =>
        fsrs.Next(fsrs.Initial(T0, fsrs.DefaultParameters), rating, T0, fsrs.DefaultParameters);

    private static double Stability(ScheduleState s) => s.Data["stability"]!.GetValue<double>();
    private static double Difficulty(ScheduleState s) => s.Data["difficulty"]!.GetValue<double>();

    [Fact]
    public void A_new_card_is_due_at_once()
    {
        Assert.Equal(T0, fsrs.Initial(T0, fsrs.DefaultParameters).DueAt);
    }

    [Theory]
    [InlineData(Rating.Hard, 1.2931, 1)]
    [InlineData(Rating.Good, 2.3065, 2)]
    [InlineData(Rating.Easy, 8.2956, 8)]
    public void The_first_answer_takes_the_initial_stability_of_its_rating(Rating rating, double stability, int days)
    {
        var state = First(rating);
        Assert.Equal(stability, Stability(state), 4);
        Assert.Equal(T0.AddDays(days), state.DueAt);
    }

    [Fact]
    public void The_first_good_takes_the_reference_initial_difficulty()
    {
        // D0(good) = w4 - e^(w5 * 2) + 1
        Assert.Equal(6.4133 - Math.Exp(0.8334 * 2) + 1, Difficulty(First(Rating.Good)), 6);
    }

    [Fact]
    public void Again_brings_the_card_back_in_ten_minutes()
    {
        Assert.Equal(T0.AddMinutes(10), First(Rating.Again).DueAt);
    }

    [Fact]
    public void After_its_stability_in_days_the_recall_chance_is_the_target_retention()
    {
        var w = FsrsScheduler.DefaultWeights;
        Assert.Equal(0.9, FsrsScheduler.Retrievability(w, 5, 5), 6);
        Assert.Equal(5, FsrsScheduler.Interval(w, 5, 0.9), 6);
    }

    [Fact]
    public void Good_answers_on_time_space_the_card_further_each_time()
    {
        var state = First(Rating.Good);
        var previous = (state.DueAt - T0).TotalDays;
        for (var i = 0; i < 5; i++)
        {
            var at = state.DueAt;
            state = fsrs.Next(state, Rating.Good, at, fsrs.DefaultParameters);
            var interval = (state.DueAt - at).TotalDays;
            Assert.True(interval > previous, $"interval {interval} after {previous}");
            previous = interval;
        }
    }

    [Fact]
    public void Forgetting_a_known_card_lowers_its_stability_and_raises_its_difficulty()
    {
        var known = fsrs.Next(First(Rating.Good), Rating.Good, T0.AddDays(2), fsrs.DefaultParameters);
        var forgotten = fsrs.Next(known, Rating.Again, known.DueAt, fsrs.DefaultParameters);
        Assert.True(Stability(forgotten) < Stability(known));
        Assert.True(Difficulty(forgotten) > Difficulty(known));
    }

    [Fact]
    public void Easier_ratings_never_schedule_sooner()
    {
        var known = fsrs.Next(First(Rating.Good), Rating.Good, T0.AddDays(2), fsrs.DefaultParameters);
        var at = known.DueAt;
        var hard = fsrs.Next(known, Rating.Hard, at, fsrs.DefaultParameters).DueAt;
        var good = fsrs.Next(known, Rating.Good, at, fsrs.DefaultParameters).DueAt;
        var easy = fsrs.Next(known, Rating.Easy, at, fsrs.DefaultParameters).DueAt;
        Assert.True(hard <= good && good <= easy);
    }

    [Fact]
    public void A_same_day_good_does_not_lower_the_stability()
    {
        var first = First(Rating.Good);
        var again = fsrs.Next(first, Rating.Good, T0.AddHours(1), fsrs.DefaultParameters);
        Assert.True(Stability(again) >= Stability(first));
    }
}
