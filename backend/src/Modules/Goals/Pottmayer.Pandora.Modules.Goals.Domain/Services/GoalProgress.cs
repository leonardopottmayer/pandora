using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Services;

/// <summary>
/// The current period of a goal on the backend, for the reminders (GO-15 to GO-17) and the Assistant. The full
/// math (pace, streak, projection) stays on the front (<c>lib/goals.ts</c>); this mirrors only what they need.
/// </summary>
public static class GoalProgress
{
    /// <summary>GO-17: how late a reminder may still go out.</summary>
    public static readonly TimeSpan ReminderGrace = TimeSpan.FromMinutes(30);

    /// <summary>The period containing <paramref name="day"/>; the whole goal for one with a deadline.</summary>
    public static (DateOnly From, DateOnly To) PeriodOf(Goal goal, DateOnly day, DayOfWeek weekStartsOn)
    {
        if (goal.Period is not { } period) return (goal.StartsOn, goal.Deadline ?? day);
        if (period == GoalPeriod.Day) return (day, day);
        if (period == GoalPeriod.Week)
        {
            var start = day.AddDays(-(((int)day.DayOfWeek - (int)weekStartsOn + 7) % 7));
            return (start, start.AddDays(6));
        }

        var months = period == GoalPeriod.Month ? 1 : period == GoalPeriod.Quarter ? 3 : 12;
        var first = new DateOnly(day.Year, period == GoalPeriod.Year ? 1 : (day.Month - 1) / months * months + 1, 1);
        return (first, first.AddMonths(months).AddDays(-1));
    }

    /// <summary>GO-5: a daily goal counts only on its weekdays (bit 0 = Monday).</summary>
    public static bool CountsOn(Goal goal, DateOnly day) =>
        goal.Period != GoalPeriod.Day || (goal.Weekdays & (1 << (((int)day.DayOfWeek + 6) % 7))) != 0;

    /// <summary>GO-4: the target in force on <paramref name="day"/> (the first one before them all).</summary>
    public static GoalTarget? TargetOn(Goal goal, DateOnly day) =>
        goal.Targets.Where(t => t.StartsOn <= day).MaxBy(t => t.StartsOn) ?? goal.Targets.MinBy(t => t.StartsOn);

    /// <summary>
    /// What the values count as: the sum, the days marked, the last value or the average; null when empty.
    /// <paramref name="chronological"/> is oldest first (see <see cref="Chronological"/>).
    /// </summary>
    public static decimal? Aggregate(GoalKind kind, IReadOnlyList<(DateOnly Day, decimal Value)> chronological)
    {
        if (kind == GoalKind.Quantity || kind == GoalKind.Duration) return chronological.Sum(e => e.Value);
        if (kind == GoalKind.Check) return chronological.Select(e => e.Day).Distinct().Count();
        if (chronological.Count == 0) return null;
        if (kind == GoalKind.Measured) return chronological[^1].Value;
        return chronological.Average(e => e.Value);
    }

    public static IReadOnlyList<(DateOnly Day, decimal Value)> Chronological(IEnumerable<GoalEntry> entries) =>
        [.. entries.OrderBy(e => e.OccurredOn).ThenBy(e => e.OccurredAt).ThenBy(e => e.CreatedAt).Select(e => (e.OccurredOn, e.Value))];

    /// <summary>
    /// GO-15, GO-17: the slot (as an instant) a reminder is due for now, or null. The latest of today's times that has
    /// passed by at most <see cref="ReminderGrace"/> and was not sent yet; earlier missed ones are dropped.
    /// </summary>
    public static DateTimeOffset? DueReminder(Goal goal, DateTimeOffset now, TimeZoneInfo zone)
    {
        if (goal.HasSource || goal.ArchivedAt is not null || goal.ReminderTimes.Length == 0) return null;

        var local = TimeZoneInfo.ConvertTime(now, zone);
        var today = DateOnly.FromDateTime(local.DateTime);
        if (today < goal.StartsOn || today > goal.Deadline || !CountsOn(goal, today)) return null;

        var nowTime = TimeOnly.FromDateTime(local.DateTime);
        foreach (var time in goal.ReminderTimes.Where(t => t <= nowTime).OrderDescending())
        {
            var wall = today.ToDateTime(time);
            if (zone.IsInvalidTime(wall)) continue;
            var slot = new DateTimeOffset(wall, zone.GetUtcOffset(wall));
            if (now - slot > ReminderGrace || slot <= goal.LastRemindedAt) return null;
            return slot;
        }

        return null;
    }

    /// <summary>
    /// GO-16: an at-least goal is done when the period's target is met; the others once anything was logged today.
    /// <paramref name="entries"/> are the goal's entries in the current period.
    /// </summary>
    public static bool IsDone(Goal goal, IReadOnlyCollection<GoalEntry> entries, DateOnly today)
    {
        if (goal.Rule != GoalRule.AtLeast) return entries.Any(e => e.OccurredOn == today);
        return Aggregate(goal.Kind, Chronological(entries)) is { } value && TargetOn(goal, today) is { } target && value >= target.Target;
    }
}
