using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.Services;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Goals.Tests;

/// <summary>G3: reminder times and shortcuts (GO-15, GO-18) and when a reminder is due (GO-16, GO-17).</summary>
public sealed class GoalReminderTests
{
    private static readonly DateOnly Today = new(2026, 12, 3); // a Thursday
    private static readonly TimeProvider Clock = TimeProvider.System;
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); // UTC-3

    private static GoalSettings Settings(TimeOnly[]? times = null, decimal[]? quick = null, short weekdays = Goal.EveryDay) =>
        new("Água", "ml", null, null, weekdays, true, GoalDisplay.Ring, null, times, quick);

    private static Goal Water(TimeOnly[]? times = null, short weekdays = Goal.EveryDay, GoalRule? rule = null) =>
        Goal.Create(Guid.NewGuid(), GoalKind.Quantity, GoalShape.Recurring, rule ?? GoalRule.AtLeast, GoalPeriod.Day,
            Settings(times ?? [new(10, 0), new(14, 0)], weekdays: weekdays), 2500, null, Today, Clock).Value!;

    /// <summary>An instant at <paramref name="hour"/>:<paramref name="minute"/> on Today in São Paulo.</summary>
    private static DateTimeOffset At(int hour, int minute = 0) => new(Today.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.FromHours(-3));

    [Fact]
    public void Times_are_sorted_whole_minutes_without_repeats()
    {
        var goal = Water([new(14, 0, 30), new(10, 0), new(14, 0)]);

        Assert.Equal([new TimeOnly(10, 0), new TimeOnly(14, 0)], goal.ReminderTimes);
    }

    [Fact]
    public void A_goal_takes_up_to_twenty_four_times_and_three_shortcuts_on_a_sum()
    {
        TimeOnly[] halfHours = [.. Enumerable.Range(0, 25).Select(i => new TimeOnly(0, 0).AddMinutes(30 * i))];
        var full = Goal.Create(Guid.NewGuid(), GoalKind.Quantity, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Day,
            Settings(halfHours[..24]), 2500, null, Today, Clock);
        var tooMany = Goal.Create(Guid.NewGuid(), GoalKind.Quantity, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Day,
            Settings(halfHours), 2500, null, Today, Clock);
        var checkShortcut = Goal.Create(Guid.NewGuid(), GoalKind.Check, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Day,
            Settings(quick: [1]), 1, null, Today, Clock);
        var fourShortcuts = Goal.Create(Guid.NewGuid(), GoalKind.Quantity, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Day,
            Settings(quick: [100, 250, 500, 750]), 2500, null, Today, Clock);

        Assert.Equal(24, full.Value!.ReminderTimes.Length);
        Assert.Equal(GoalErrors.InvalidReminders.Code, tooMany.Errors.Single().Code);
        Assert.Equal(GoalErrors.InvalidQuickValues.Code, checkShortcut.Errors.Single().Code);
        Assert.Equal(GoalErrors.InvalidQuickValues.Code, fourShortcuts.Errors.Single().Code);
    }

    [Fact]
    public void The_latest_passed_time_is_due_once_and_only_within_thirty_minutes()
    {
        var goal = Water();

        Assert.Null(GoalProgress.DueReminder(goal, At(9, 59), SaoPaulo));
        // GO-17: at 14:10 the 10:00 is dropped and the 14:00 is due.
        var slot = GoalProgress.DueReminder(goal, At(14, 10), SaoPaulo);
        Assert.Equal(At(14), slot);

        goal.MarkReminded(slot!.Value);
        Assert.Equal(TimeSpan.Zero, goal.LastRemindedAt!.Value.Offset); // stored as UTC for timestamptz
        Assert.Null(GoalProgress.DueReminder(goal, At(14, 11), SaoPaulo));
        Assert.Null(GoalProgress.DueReminder(Water(), At(14, 31), SaoPaulo));
    }

    [Fact]
    public void No_reminder_on_a_day_that_does_not_count_or_on_an_archived_goal()
    {
        var weekdaysButThursday = (short)(Goal.EveryDay & ~(1 << 3));
        var archived = Water();
        archived.SetArchived(true, Clock);

        Assert.Null(GoalProgress.DueReminder(Water(weekdays: weekdaysButThursday), At(10, 5), SaoPaulo));
        Assert.Null(GoalProgress.DueReminder(archived, At(10, 5), SaoPaulo));
    }

    [Fact]
    public void Done_is_the_target_met_for_at_least_and_anything_today_for_the_rest()
    {
        var water = Water();
        GoalEntry Log(Goal g, decimal v, DateOnly? day = null) => GoalEntry.Create(g.Id, g.UserId, day ?? Today, null, v, null, Clock);

        Assert.False(GoalProgress.IsDone(water, [Log(water, 2000)], Today));
        Assert.True(GoalProgress.IsDone(water, [Log(water, 2000), Log(water, 500)], Today));

        var limit = Water(rule: GoalRule.AtMost);
        Assert.False(GoalProgress.IsDone(limit, [], Today));
        Assert.True(GoalProgress.IsDone(limit, [Log(limit, 100)], Today));
    }

    [Fact]
    public void A_week_starts_on_the_users_first_day()
    {
        var weekly = Goal.Create(Guid.NewGuid(), GoalKind.Duration, GoalShape.Recurring, GoalRule.AtLeast, GoalPeriod.Week,
            Settings([]), 300, null, Today, Clock).Value!;

        Assert.Equal((new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 6)), GoalProgress.PeriodOf(weekly, Today, DayOfWeek.Monday));
        Assert.Equal((new DateOnly(2026, 11, 29), new DateOnly(2026, 12, 5)), GoalProgress.PeriodOf(weekly, Today, DayOfWeek.Sunday));
    }
}
