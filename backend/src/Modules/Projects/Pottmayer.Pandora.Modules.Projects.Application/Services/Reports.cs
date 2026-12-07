using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Reporting;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// The report numbers, computed from item timelines (ADR 0007). Pure: the loading is <see cref="ReportLoader"/>'s.
/// Removed items and days before an item existed count nowhere; done means the completed category.
/// </summary>
public static class Reports
{
    public const string Points = "points";
    public const string Hours = "hours";
    public const string Count = "count";
    public const int MaxDays = 366;
    public const int MaxRows = 1000;

    public static Result<string> Metric(string? metric)
    {
        var value = string.IsNullOrWhiteSpace(metric) ? Points : metric.Trim().ToLowerInvariant();
        return value is Points or Hours or Count ? Result<string>.Success(value) : Result<string>.Failure([ReportErrors.InvalidMetric]);
    }

    /// <summary>A range from the request, or the <paramref name="defaultDays"/> ending today; checked for order and length.</summary>
    public static Result<(DateOnly From, DateOnly To)> Range(DateOnly? from, DateOnly? to, int defaultDays, DateOnly today)
    {
        var end = to ?? today;
        var start = from ?? end.AddDays(1 - defaultDays);
        if (start > end) return Result<(DateOnly, DateOnly)>.Failure([ReportErrors.InvalidRange]);
        if (end.DayNumber - start.DayNumber + 1 > MaxDays) return Result<(DateOnly, DateOnly)>.Failure([ReportErrors.RangeTooLong]);
        return Result<(DateOnly, DateOnly)>.Success((start, end));
    }

    public static decimal Value(ItemDay day, string metric) => metric switch
    {
        Hours => day.RemainingWork ?? 0,
        Count => 1,
        _ => day.StoryPoints ?? 0,
    };

    private static bool Counts(ItemDay day) => day.Exists && day.Category != StateCategory.Removed;

    /// <summary>Scope and its completed part on one day, over the items <paramref name="inScope"/> takes on that day.</summary>
    public static (decimal Scope, decimal Completed) ScopeOn(
        IEnumerable<ItemTimeline> timelines, DateOnly day, Func<ItemDay, bool> inScope, string metric)
    {
        decimal scope = 0, completed = 0;
        foreach (var timeline in timelines)
        {
            var at = timeline.At(day);
            if (!Counts(at) || !inScope(at)) continue;
            var value = Value(at, metric);
            scope += value;
            if (at.Category == StateCategory.Completed) completed += value;
        }
        return (scope, completed);
    }

    /// <param name="isWorkingDay">Where the ideal line falls; null draws no ideal line.</param>
    public static BurndownDto Burndown(
        IReadOnlyList<ItemTimeline> timelines, Func<ItemDay, bool> inScope, DateOnly from, DateOnly to, DateOnly today,
        string metric, Func<DateOnly, bool>? isWorkingDay)
    {
        var days = Days(from, to).ToList();
        var start = ScopeOn(timelines, from <= today ? from : today, inScope, metric).Scope;
        var working = isWorkingDay is null ? [] : days.Where(isWorkingDay).ToList();

        decimal? Ideal(DateOnly day)
        {
            if (isWorkingDay is null) return null;
            if (working.Count <= 1) return day < to ? start : 0;
            var index = Math.Max(0, working.Count(w => w <= day) - 1);
            return Math.Round(start * (1 - (decimal)index / (working.Count - 1)), 2);
        }

        return new BurndownDto(metric, from, to, [.. days.Select(day =>
        {
            if (day > today) return new BurndownDayDto(day, null, null, null, Ideal(day));
            var (scope, completed) = ScopeOn(timelines, day, inScope, metric);
            return new BurndownDayDto(day, scope - completed, completed, scope, Ideal(day));
        })]);
    }

    public static FlowDto Flow(IReadOnlyList<ItemTimeline> timelines, DateOnly from, DateOnly to, DateOnly today)
    {
        var last = to < today ? to : today;
        return new FlowDto(from, to, [.. Days(from, last).Select(day =>
        {
            var at = timelines.Select(t => t.At(day)).Where(Counts).GroupBy(d => d.Category).ToDictionary(g => g.Key, g => g.Count());
            return new FlowDayDto(
                day, at.GetValueOrDefault(StateCategory.Proposed), at.GetValueOrDefault(StateCategory.InProgress),
                at.GetValueOrDefault(StateCategory.Resolved), at.GetValueOrDefault(StateCategory.Completed));
        })]);
    }

    public static LeadCycleDto LeadCycle(IReadOnlyList<ItemTimeline> timelines, DateOnly from, DateOnly to, Func<ItemTimeline, string> key)
    {
        var items = timelines
            .Select(t => (Timeline: t, Completed: t.CompletedOn()))
            .Where(x => x.Completed is { } day && from <= day && day <= to)
            .Select(x =>
            {
                var done = x.Completed!.Value;
                var started = x.Timeline.FirstDayIn(StateCategory.InProgress) ?? x.Timeline.FirstDayIn(StateCategory.Resolved);
                int? cycle = started is { } s && s <= done ? done.DayNumber - s.DayNumber : null;
                return new LeadCycleItemDto(
                    x.Timeline.Item.Id, key(x.Timeline), x.Timeline.Item.Title, done, done.DayNumber - x.Timeline.CreatedOn.DayNumber, cycle);
            })
            .OrderByDescending(i => i.CompletedOn).ThenBy(i => i.Key)
            .ToList();

        return new LeadCycleDto(
            [.. items.Take(MaxRows)],
            Percentiles([.. items.Select(i => (decimal)i.LeadDays)]),
            Percentiles([.. items.Where(i => i.CycleDays is not null).Select(i => (decimal)i.CycleDays!.Value)]));
    }

    public static TrendDto Trend(IReadOnlyList<ItemTimeline> timelines, DateOnly from, DateOnly to, DateOnly today)
    {
        var weeks = new List<TrendWeekDto>();
        for (var week = Monday(from); week <= to; week = week.AddDays(7))
        {
            var end = week.AddDays(6);
            var openOn = end < today ? end : today;
            weeks.Add(new TrendWeekDto(
                week,
                timelines.Count(t => week <= t.CreatedOn && t.CreatedOn <= end),
                timelines.Count(t => t.FirstDayIn(StateCategory.Completed) is { } c && week <= c && c <= end),
                timelines.Count(t => t.At(openOn) is var at && Counts(at) && at.Category != StateCategory.Completed)));
        }
        return new TrendDto(weeks);
    }

    /// <summary>By nearest rank; null for no values.</summary>
    public static PercentilesDto? Percentiles(IReadOnlyList<decimal> values)
    {
        if (values.Count == 0) return null;
        var sorted = values.Order().ToList();
        decimal Rank(int p) => sorted[Math.Max(0, (int)Math.Ceiling(p / 100m * sorted.Count) - 1)];
        return new PercentilesDto(Rank(50), Rank(85), Rank(95), Math.Round(sorted.Average(), 2));
    }

    public static DateOnly Monday(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    public static bool IsWeekday(DateOnly day) => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    private static IEnumerable<DateOnly> Days(DateOnly from, DateOnly to)
    {
        for (var day = from; day <= to; day = day.AddDays(1)) yield return day;
    }
}
