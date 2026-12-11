using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Reporting;
using Pottmayer.Pandora.Modules.Projects.Domain.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

/// <summary>Replaying an item's history day by day (ADR 0007) and the report numbers built on it.</summary>
public sealed class ReportTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private const string Sprint = "2026 › Sprint 1";
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
    private readonly IReadOnlyList<ItemType> _types = ProcessTemplates.Build(ProcessTemplate.Agile, ProjectId).Types;

    private static DateOnly D(int day) => new(2026, 12, day);

    private static TimeProvider At(int day, int hour = 12) => new FixedTime(new DateTimeOffset(2026, 12, day, hour, 0, 0, TimeSpan.Zero));

    /// <summary>An item created on <paramref name="createdDay"/> with its creation revision, then the given revisions.</summary>
    private (WorkItem Item, List<ItemRevision> Revisions) Item(
        string type, string state, int createdDay, decimal? points, string? _, params (int Day, int Hour, FieldChange[] Changes)[] later)
    {
        var itemType = _types.Single(t => t.Name == type);
        var item = WorkItem.Create(ProjectId, 1, itemType.Id, null, itemType.States.Single(s => s.Name == state),
            new WorkItemFields("Item", null, null, null, null, points, null, null, null, null, null, null, []), Me, At(createdDay)).Value!;
        var revisions = later.Select(r => ItemRevision.Create(item.Id, Me, r.Changes, At(r.Day, r.Hour))).ToList();
        return (item, revisions);
    }

    private ItemTimeline Timeline((WorkItem Item, List<ItemRevision> Revisions) x, string? iteration = Sprint, TimeZoneInfo? zone = null) =>
        ItemTimeline.Build(x.Item, x.Revisions, _types, iteration, null, zone ?? Utc);

    private static FieldChange C(string field, string? old, string? @new) => new(field, old, @new);

    [Fact]
    public void Replays_the_values_of_each_day_from_the_history()
    {
        var timeline = Timeline(Item("User Story", "Closed", 1, 5, Sprint,
            (1, 12, [C("type", null, "User Story"), C("state", null, "New"), C("storyPoints", null, "3")]),
            (3, 9, [C("state", "New", "Active")]),
            (5, 9, [C("state", "Active", "Closed"), C("storyPoints", "3", "5")])));

        Assert.False(timeline.At(D(30).AddMonths(-1)).Exists);
        Assert.Equal((StateCategory.Proposed, 3m), (timeline.At(D(2)).Category, timeline.At(D(2)).StoryPoints!.Value));
        Assert.Equal(StateCategory.InProgress, timeline.At(D(4)).Category);
        Assert.Equal((StateCategory.Completed, 5m), (timeline.At(D(5)).Category, timeline.At(D(5)).StoryPoints!.Value));
        Assert.Equal(D(3), timeline.FirstDayIn(StateCategory.InProgress));
        Assert.Equal(D(5), timeline.CompletedOn());
    }

    [Fact]
    public void A_field_the_history_never_touches_keeps_its_current_value()
    {
        var timeline = Timeline(Item("User Story", "Active", 1, 8, Sprint));

        Assert.Equal(8m, timeline.At(D(1)).StoryPoints);
        Assert.Equal(Sprint, timeline.At(D(1)).IterationPath);
        Assert.Equal(StateCategory.InProgress, timeline.At(D(10)).Category);
    }

    [Fact]
    public void The_last_revision_of_a_day_wins()
    {
        var timeline = Timeline(Item("Bug", "Resolved", 1, null, Sprint,
            (2, 9, [C("state", "New", "Active")]),
            (2, 15, [C("state", "Active", "Resolved")])));

        Assert.Equal(StateCategory.Proposed, timeline.At(D(1)).Category);
        Assert.Equal(StateCategory.Resolved, timeline.At(D(2)).Category);
    }

    [Fact]
    public void A_state_or_type_name_no_longer_in_the_process_falls_back()
    {
        var timeline = Timeline(Item("Bug", "Active", 1, null, Sprint,
            (2, 9, [C("type", "Defect", "Bug"), C("state", "Triage", "Active")])));

        // "Defect" is gone, so the current type reads "Triage", which it does not have: proposed.
        Assert.Equal(StateCategory.Proposed, timeline.At(D(1)).Category);
        Assert.Equal(StateCategory.InProgress, timeline.At(D(2)).Category);
    }

    [Fact]
    public void A_reopened_item_is_completed_on_its_last_close()
    {
        var timeline = Timeline(Item("Bug", "Closed", 1, null, Sprint,
            (2, 9, [C("state", "New", "Closed")]),
            (3, 9, [C("state", "Closed", "Active")]),
            (6, 9, [C("state", "Active", "Closed")])));

        Assert.Equal(D(6), timeline.CompletedOn());
        Assert.Equal(D(2), timeline.FirstDayIn(StateCategory.Completed));
    }

    [Fact]
    public void Days_are_counted_in_the_given_time_zone()
    {
        var saoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        // 01:00 UTC on the 8th is 22:00 on the 7th in São Paulo.
        var timeline = Timeline(Item("Bug", "Active", 1, null, Sprint, (8, 1, [C("state", "New", "Active")])), zone: saoPaulo);

        Assert.Equal(StateCategory.InProgress, timeline.At(D(7)).Category);
        Assert.Equal(D(7), timeline.FirstDayIn(StateCategory.InProgress));
    }

    [Fact]
    public void Burndown_counts_scope_as_items_enter_the_sprint_and_draws_the_ideal_on_working_days()
    {
        var planned = Timeline(Item("User Story", "Closed", 1, 6, Sprint, (9, 9, [C("state", "New", "Closed")])));
        var added = Timeline(Item("User Story", "New", 1, 4, Sprint, (10, 9, [C("iteration", null, Sprint)])));
        var removed = Timeline(Item("User Story", "Removed", 1, 100, Sprint, (8, 9, [C("state", "New", "Removed")])));
        var working = Enumerable.Range(7, 12).Select(D).Where(Reports.IsWeekday).ToHashSet();

        var report = Reports.Burndown([planned, added, removed], d => d.IterationPath == Sprint, D(7), D(18), D(14), Reports.Points, working.Contains);

        var byDay = report.Days.ToDictionary(d => d.Day);
        Assert.Equal((106m, 0m), (byDay[D(7)].Scope!.Value, byDay[D(7)].Completed!.Value));
        Assert.Equal((6m, 6m, 0m), (byDay[D(9)].Scope!.Value, byDay[D(9)].Completed!.Value, byDay[D(9)].Remaining!.Value));
        Assert.Equal((10m, 4m), (byDay[D(10)].Scope!.Value, byDay[D(10)].Remaining!.Value));
        Assert.Null(byDay[D(15)].Scope);
        // Ideal: from the first day's scope to zero on the last working day, flat over the weekend.
        Assert.Equal(106m, byDay[D(7)].Ideal);
        Assert.Equal(byDay[D(11)].Ideal, byDay[D(13)].Ideal);
        Assert.Equal(0m, byDay[D(18)].Ideal);
    }

    [Fact]
    public void Flow_and_trend_count_items_by_category_and_week()
    {
        var closed = Timeline(Item("Bug", "Closed", 1, null, null, (3, 9, [C("state", "New", "Closed")])));
        var open = Timeline(Item("Bug", "Active", 2, null, null, (4, 9, [C("state", "New", "Active")])));

        var flow = Reports.Flow([closed, open], D(1), D(4), D(10)).Days.ToDictionary(d => d.Day);
        Assert.Equal((1, 0, 0), (flow[D(1)].Proposed, flow[D(1)].InProgress, flow[D(1)].Completed));
        Assert.Equal((0, 1, 1), (flow[D(4)].Proposed, flow[D(4)].InProgress, flow[D(4)].Completed));

        var week = Reports.Trend([closed, open], D(1), D(6), D(10)).Weeks.Single();
        Assert.Equal((D(30).AddMonths(-1), 2, 1, 1), (week.WeekStart, week.Opened, week.Closed, week.Open));
    }

    [Fact]
    public void Lead_and_cycle_time_with_percentiles()
    {
        var item = Timeline(Item("Bug", "Closed", 1, null, null,
            (3, 9, [C("state", "New", "Active")]),
            (6, 9, [C("state", "Active", "Closed")])));

        var report = Reports.LeadCycle([item], D(1), D(10), _ => "PAN-1");

        var row = Assert.Single(report.Items);
        Assert.Equal((5, (int?)3), (row.LeadDays, row.CycleDays));
        Assert.Equal(5m, report.Lead!.P50);
        Assert.Equal(new PercentilesDto(2, 4, 4, 2.5m), Reports.Percentiles([1, 2, 3, 4]));
        Assert.Null(Reports.Percentiles([]));
    }

    [Fact]
    public void Ranges_are_checked()
    {
        Assert.Equal((D(1), D(30)), Reports.Range(null, null, 30, D(30)).Value);
        Assert.True(Reports.Range(D(10), D(1), 30, D(30)).IsFailure);
        Assert.True(Reports.Range(new DateOnly(2025, 1, 1), D(30), 30, D(30)).IsFailure);
        Assert.True(Reports.Metric("weight").IsFailure);
        Assert.Equal("count", Reports.Metric(" Count ").Value);
    }
}
