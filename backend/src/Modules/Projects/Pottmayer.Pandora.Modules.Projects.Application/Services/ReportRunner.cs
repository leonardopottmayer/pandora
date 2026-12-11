using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Modules.Projects.Domain.Reporting;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// Loads what the reports read (the project's items, their history, the process, iterations and releases) and runs
/// each report. ponytail: every report loads the whole project's history (ADR 0007); add snapshots if it gets slow.
/// </summary>
public sealed class ReportRunner
{
    private readonly IDataContext _ctx;
    private readonly Project _project;
    private readonly Guid _userId;
    private readonly TimeZoneInfo _zone;

    public DateOnly Today { get; }
    public QueryScope Scope { get; private init; } = null!;
    public IReadOnlyList<Iteration> Iterations { get; private init; } = [];
    public IReadOnlyList<Release> Releases { get; private init; } = [];
    public IReadOnlyList<BacklogLevel> Levels { get; private init; } = [];
    public IReadOnlyList<ItemTimeline> Timelines { get; private init; } = [];

    private ReportRunner(IDataContext ctx, Project project, Guid userId, TimeZoneInfo zone, DateOnly today) =>
        (_ctx, _project, _userId, _zone, Today) = (ctx, project, userId, zone, today);

    public static async Task<ReportRunner> LoadAsync(
        IDataContext ctx, Project project, Guid userId, TimeZoneInfo zone, DateOnly today, CancellationToken ct)
    {
        var scope = await QueryRunner.LoadScopeAsync(ctx, project, userId, today, ct);
        var items = await ctx.AcquireRepository<IWorkItemRepository>().ListAsync(project.Id, null, null, ct);
        var revisions = (await ctx.AcquireRepository<IItemRevisionRepository>().ListForProjectAsync(project.Id, ct)).ToLookup(r => r.ItemId);
        return new ReportRunner(ctx, project, userId, zone, today)
        {
            Scope = scope,
            Iterations = await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(project.Id, ct),
            Releases = await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(project.Id, ct),
            Levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, ct),
            Timelines = [.. items.Select(i => ItemTimeline.Build(
                i, revisions[i.Id], scope.Types,
                i.IterationId is { } it ? scope.IterationPaths.GetValueOrDefault(it) : null,
                i.ReleaseId is { } r ? scope.ReleaseNames.GetValueOrDefault(r) : null, zone))],
        };
    }

    public string KeyOf(ItemTimeline timeline) => $"{_project.Key}-{timeline.Item.Number}";

    /// <param name="current">The current sprint (<c>@current-sprint</c>) instead of <paramref name="iterationId"/>.</param>
    public Result<BurndownDto> Burndown(Guid? iterationId, Guid? releaseId, string? metric, bool current = false)
    {
        var m = Reports.Metric(metric);
        if (m.IsFailure) return Result<BurndownDto>.Failure([.. m.Errors]);
        if (current)
        {
            if (iterationId is not null || releaseId is not null) return Result<BurndownDto>.Failure([ReportErrors.SprintOrRelease]);
            if (Scope.CurrentSprint is not { } sprintNow) return Result<BurndownDto>.Failure([ReportErrors.NoCurrentSprint]);
            iterationId = sprintNow.Id;
        }
        if ((iterationId is null) == (releaseId is null)) return Result<BurndownDto>.Failure([ReportErrors.SprintOrRelease]);

        if (iterationId is { } id)
        {
            if (Iterations.FirstOrDefault(i => i.Id == id) is not { } sprint) return Result<BurndownDto>.Failure([IterationErrors.NotFound]);
            if (sprint.StartDate is not { } start || sprint.EndDate is not { } end) return Result<BurndownDto>.Failure([ReportErrors.NotASprint]);
            var path = Scope.IterationPaths[id];
            var working = sprint.WorkingDays().ToHashSet();
            return Result<BurndownDto>.Success(Reports.Burndown(
                Timelines, d => d.IterationPath == path, start, end, Today, m.Value!, working.Contains));
        }

        if (Releases.FirstOrDefault(r => r.Id == releaseId) is not { } release) return Result<BurndownDto>.Failure([ReleaseErrors.NotFound]);
        bool InRelease(ItemDay d) => d.ReleaseName == release.Name;
        // From the first day an item was in the release to the target date, or today when later or missing.
        var first = Timelines.Select(t => FirstDay(t, InRelease)).OfType<DateOnly>().DefaultIfEmpty(Today).Min();
        var last = release.TargetDate is { } target && target > Today ? target : Today;
        if (last.DayNumber - first.DayNumber + 1 > Reports.MaxDays) first = last.AddDays(1 - Reports.MaxDays);
        return Result<BurndownDto>.Success(Reports.Burndown(
            Timelines, InRelease, first, last, Today, m.Value!, release.TargetDate is null ? null : Reports.IsWeekday));
    }

    public Result<VelocityDto> Velocity(int? count, string? metric)
    {
        var m = Reports.Metric(metric);
        if (m.IsFailure) return Result<VelocityDto>.Failure([.. m.Errors]);
        var n = count ?? 6;
        if (n is < 1 or > 20) return Result<VelocityDto>.Failure([ReportErrors.InvalidCount]);

        var sprints = Iterations.Where(i => i.IsSprint && i.IsClosed).OrderByDescending(i => i.EndDate).Take(n).OrderBy(i => i.EndDate)
            .Select(s =>
            {
                var path = Scope.IterationPaths[s.Id];
                bool InSprint(ItemDay d) => d.IterationPath == path;
                return new VelocitySprintDto(
                    s.Id, s.Name, s.StartDate!.Value, s.EndDate!.Value,
                    Reports.ScopeOn(Timelines, s.StartDate!.Value, InSprint, m.Value!).Scope,
                    Reports.ScopeOn(Timelines, s.EndDate!.Value, InSprint, m.Value!).Completed);
            }).ToList();
        return Result<VelocityDto>.Success(new VelocityDto(
            m.Value!, sprints, sprints.Count == 0 ? 0 : Math.Round(sprints.Average(s => s.Completed), 2)));
    }

    public async Task<Result<FlowDto>> FlowAsync(DateOnly? from, DateOnly? to, Guid? levelId, Guid? savedQueryId, CancellationToken ct)
    {
        var range = Reports.Range(from, to, 30, Today);
        if (range.IsFailure) return Result<FlowDto>.Failure([.. range.Errors]);
        var items = await NarrowAsync(levelId, savedQueryId, null, ct);
        if (items.IsFailure) return Result<FlowDto>.Failure([.. items.Errors]);
        return Result<FlowDto>.Success(Reports.Flow(items.Value!, range.Value.From, range.Value.To, Today));
    }

    public async Task<Result<LeadCycleDto>> LeadCycleAsync(DateOnly? from, DateOnly? to, Guid? levelId, Guid? savedQueryId, CancellationToken ct)
    {
        var range = Reports.Range(from, to, 90, Today);
        if (range.IsFailure) return Result<LeadCycleDto>.Failure([.. range.Errors]);
        var items = await NarrowAsync(levelId, savedQueryId, null, ct);
        if (items.IsFailure) return Result<LeadCycleDto>.Failure([.. items.Errors]);
        return Result<LeadCycleDto>.Success(Reports.LeadCycle(items.Value!, range.Value.From, range.Value.To, KeyOf));
    }

    /// <summary>Opened vs closed per week of the items a saved query or a text matches; by default <c>type = Bug</c>.</summary>
    public async Task<Result<TrendDto>> TrendAsync(DateOnly? from, DateOnly? to, Guid? savedQueryId, string? text, CancellationToken ct)
    {
        var range = Reports.Range(from, to, 12 * 7, Today);
        if (range.IsFailure) return Result<TrendDto>.Failure([.. range.Errors]);
        var items = await NarrowAsync(null, savedQueryId, savedQueryId is null ? text ?? "type = Bug" : null, ct);
        if (items.IsFailure) return Result<TrendDto>.Failure([.. items.Errors]);
        return Result<TrendDto>.Success(Reports.Trend(items.Value!, range.Value.From, range.Value.To, Today));
    }

    private static readonly string[] Charts = ["pie", "bar", "stacked-bar", "pivot", "trend"];
    private static readonly string[] NotGroups = ["key", "title", "rank"];

    /// <summary>A query (saved, as a tree or as text: exactly one) as a chart; <c>trend</c> is the flow of the items it matches now.</summary>
    public async Task<Result<QueryChartDto>> QueryChartAsync(
        Guid? savedQueryId, Query? query, string? text, string chart, string? groupBy, string? splitBy, string? aggregate,
        DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        if (!Charts.Contains(chart)) return Result<QueryChartDto>.Failure([ReportErrors.InvalidChart]);
        if (new object?[] { savedQueryId, query, text }.Count(x => x is not null) != 1)
            return Result<QueryChartDto>.Failure([QueryErrors.NeedsQueryOrText]);
        if (savedQueryId is { } id)
        {
            var saved = await SavedQueryAsync(id, ct);
            if (saved.IsFailure) return Result<QueryChartDto>.Failure([.. saved.Errors]);
            query = saved.Value!;
        }
        var compiled = await CompileAsync(query, text, ct);
        if (compiled.IsFailure) return Result<QueryChartDto>.Failure([.. compiled.Errors]);
        var rows = compiled.Value.Rows.Where(compiled.Value.Compiled.Matches).ToList();

        if (chart == "trend")
        {
            var range = Reports.Range(from, to, 30, Today);
            if (range.IsFailure) return Result<QueryChartDto>.Failure([.. range.Errors]);
            var ids = rows.Select(r => r.Item.Id).ToHashSet();
            var flow = Reports.Flow([.. Timelines.Where(t => ids.Contains(t.Item.Id))], range.Value.From, range.Value.To, Today);
            return Result<QueryChartDto>.Success(new QueryChartDto(chart, null, null, "count", [], rows.Count, flow));
        }

        if (GroupField(groupBy) is not { } group) return Result<QueryChartDto>.Failure([ReportErrors.InvalidGroupBy]);
        QueryField? split = null;
        if (!string.IsNullOrWhiteSpace(splitBy))
        {
            if (chart is not ("stacked-bar" or "pivot") || GroupField(splitBy) is not { } s) return Result<QueryChartDto>.Failure([ReportErrors.InvalidGroupBy]);
            split = s;
        }

        var agg = string.IsNullOrWhiteSpace(aggregate) ? "count" : aggregate.Trim();
        Func<QueryRow, decimal> value = _ => 1;
        if (agg != "count")
        {
            if (!agg.StartsWith("sum:", StringComparison.Ordinal)
                || !Scope.Fields.TryGetValue(agg[4..], out var summed) || summed.Kind != QueryFieldKind.Number)
                return Result<QueryChartDto>.Failure([ReportErrors.InvalidAggregate]);
            value = r => summed.Value(r) as decimal? ?? 0;
        }

        var points = rows
            .SelectMany(r => GroupValues(group, r).SelectMany(g => (split is null ? [null] : GroupValues(split, r)).Select(s => (g, s, Value: value(r)))))
            .GroupBy(p => (p.g, p.s))
            .Select(x => new QueryChartPointDto(x.Key.g, x.Key.s, x.Sum(p => p.Value)))
            .OrderByDescending(p => p.Value).ThenBy(p => p.Group).ThenBy(p => p.Split)
            .ToList();
        return Result<QueryChartDto>.Success(new QueryChartDto(chart, group.Id, split?.Id, agg, points, rows.Sum(value), null));
    }

    private QueryField? GroupField(string? id) =>
        !string.IsNullOrWhiteSpace(id) && Scope.Fields.TryGetValue(id, out var field)
        && field.Shown && field.Kind != QueryFieldKind.Relation && !NotGroups.Contains(field.Id)
            ? field
            : null;

    /// <summary>A row's group values: one per entry of a list (tags), else its shown value; empty is null.</summary>
    private static IEnumerable<string?> GroupValues(QueryField field, QueryRow row)
    {
        if (field.Kind == QueryFieldKind.List)
            return (field.Display?.Invoke(row) ?? field.Value(row)) is IEnumerable<string> list && list.Any() ? [.. list] : [null];
        return [QueryRunner.Display(field, row) switch
        {
            null => null,
            decimal d => d.ToString("0.############", System.Globalization.CultureInfo.InvariantCulture),
            var other => Convert.ToString(other, System.Globalization.CultureInfo.InvariantCulture),
        }];
    }

    /// <summary>The query a saved query holds, when the caller can see it.</summary>
    public async Task<Result<Query>> SavedQueryAsync(Guid id, CancellationToken ct) =>
        await _ctx.AcquireRepository<ISavedQueryRepository>().FindVisibleAsync(_project.Id, _userId, id, ct) is { } saved
            ? Result<Query>.Success(Query.FromJson(saved.Query))
            : Result<Query>.Failure([QueryErrors.NotFound]);

    /// <summary>The rows of the project's items as a query reads them now, and the compiled query.</summary>
    public async Task<Result<(CompiledQuery Compiled, IReadOnlyList<QueryRow> Rows)>> CompileAsync(Query? query, string? text, CancellationToken ct)
    {
        if ((query is null) == (text is null)) return Result<(CompiledQuery, IReadOnlyList<QueryRow>)>.Failure([QueryErrors.NeedsQueryOrText]);
        if (text is not null)
        {
            var parsed = QueryParser.Parse(text, Scope.CustomFields);
            if (parsed.IsFailure) return Result<(CompiledQuery, IReadOnlyList<QueryRow>)>.Failure([.. parsed.Errors]);
            query = parsed.Value!;
        }
        var compiled = QueryCompiler.Compile(query!, Scope);
        if (compiled.IsFailure) return Result<(CompiledQuery, IReadOnlyList<QueryRow>)>.Failure([.. compiled.Errors]);
        var rows = await QueryRunner.LoadRowsAsync(_ctx, _project, Scope, compiled.Value!.NeedsHistory, compiled.Value!.NeedsLinks, ct);
        return Result<(CompiledQuery, IReadOnlyList<QueryRow>)>.Success((compiled.Value!, rows));
    }

    /// <summary>The timelines of the items of a level (by their type now), or of the items a query matches now; all without either.</summary>
    public async Task<Result<IReadOnlyList<ItemTimeline>>> NarrowAsync(Guid? levelId, Guid? savedQueryId, string? text, CancellationToken ct)
    {
        IEnumerable<ItemTimeline> items = Timelines;
        if (levelId is { } level)
        {
            if (Levels.All(l => l.Id != level)) return Result<IReadOnlyList<ItemTimeline>>.Failure([ProcessErrors.LevelNotFound]);
            var types = Scope.Types.Where(t => t.BacklogLevelId == level).Select(t => t.Id).ToHashSet();
            items = items.Where(t => types.Contains(t.Item.ItemTypeId));
        }
        if (savedQueryId is not null || text is not null)
        {
            Query? query = null;
            if (savedQueryId is { } id)
            {
                var saved = await SavedQueryAsync(id, ct);
                if (saved.IsFailure) return Result<IReadOnlyList<ItemTimeline>>.Failure([.. saved.Errors]);
                query = saved.Value!;
            }
            var compiled = await CompileAsync(query, query is null ? text : null, ct);
            if (compiled.IsFailure) return Result<IReadOnlyList<ItemTimeline>>.Failure([.. compiled.Errors]);
            var matched = compiled.Value.Rows.Where(compiled.Value.Compiled.Matches).Select(r => r.Item.Id).ToHashSet();
            items = items.Where(t => matched.Contains(t.Item.Id));
        }
        return Result<IReadOnlyList<ItemTimeline>>.Success([.. items]);
    }

    private DateOnly? FirstDay(ItemTimeline timeline, Func<ItemDay, bool> test)
    {
        for (var day = timeline.CreatedOn; day <= Today; day = day.AddDays(1))
            if (test(timeline.At(day))) return day;
        return null;
    }
}
