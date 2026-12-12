using System.Globalization;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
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
/// Runs queries in memory over a project's items (ponytail: fine for a single user's projects; translate to SQL past a
/// few tens of thousands of items). The history loads only when the filter reads it.
/// </summary>
public static class QueryRunner
{
    public const int MaxRows = 1000;

    /// <summary>The UTC date. Only where no user's zone is at hand (board style rules); queries use <see cref="ClockAsync"/>.</summary>
    public static DateOnly Today(TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    /// <summary>The caller's effective time zone and today in it: what @today and every report day mean (ADR 0007).</summary>
    public static async Task<(TimeZoneInfo Zone, DateOnly Today)> ClockAsync(
        IEffectiveTimeZoneResolver zones, TimeProvider timeProvider, Guid userId, CancellationToken ct)
    {
        var zone = await zones.ResolveAsync(userId, null, ct);
        return (zone, ItemTimeline.DayOf(timeProvider.GetUtcNow(), zone));
    }

    public static async Task<QueryScope> LoadScopeAsync(IDataContext ctx, Project project, Guid userId, DateOnly today, CancellationToken ct)
    {
        var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, ct);
        var iterations = await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(project.Id, ct);
        var fields = await ctx.AcquireRepository<ICustomFieldRepository>().ListForProjectAsync(project.Id, ct);
        var areas = await ctx.AcquireRepository<IAreaRepository>().ListForProjectAsync(project.Id, ct);
        var releases = await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(project.Id, ct);
        return new QueryScope(userId, today, types, iterations, fields, areas, releases)
        {
            ProjectKey = project.Key,
            PreviousKeys = project.KeyAliases.Select(a => a.Key).ToHashSet(),
        };
    }

    public static async Task<IReadOnlyList<QueryRow>> LoadRowsAsync(
        IDataContext ctx, Project project, QueryScope scope, bool history, bool links, CancellationToken ct, WorkItem? changed = null)
    {
        var repository = ctx.AcquireRepository<IWorkItemRepository>();
        var items = await repository.ListAsync(project.Id, null, null, ct);
        if (changed is not null) items = [.. items.Select(i => i.Id == changed.Id ? changed : i)];
        var revisions = history ? await ctx.AcquireRepository<IItemRevisionRepository>().ListForProjectAsync(project.Id, ct) : null;
        return QueryRow.Build(project.Key, items, scope, revisions, links ? await repository.ListProjectLinksAsync(project.Id, ct) : null);
    }

    /// <summary>Reads, checks and runs a query given as a tree or as text (exactly one).</summary>
    public static async Task<Result<QueryResultDto>> RunAsync(
        IDataContext ctx, Project project, Guid userId, DateOnly today, Query? query, string? text, CancellationToken ct)
    {
        if ((query is null) == (text is null)) return Result<QueryResultDto>.Failure([QueryErrors.NeedsQueryOrText]);
        var scope = await LoadScopeAsync(ctx, project, userId, today, ct);
        if (text is not null)
        {
            var parsed = QueryParser.Parse(text, scope.CustomFields);
            if (parsed.IsFailure) return Result<QueryResultDto>.Failure([.. parsed.Errors]);
            query = parsed.Value!;
        }

        var compiled = QueryCompiler.Compile(query!, scope);
        if (compiled.IsFailure) return Result<QueryResultDto>.Failure([.. compiled.Errors]);
        var rows = await LoadRowsAsync(ctx, project, scope, compiled.Value!.NeedsHistory, compiled.Value!.NeedsLinks, ct);
        return Result<QueryResultDto>.Success(Run(query!, compiled.Value!, scope, rows));
    }

    /// <summary>Filters, orders (tree: matches plus ancestors, depth first), groups and caps the rows.</summary>
    public static QueryResultDto Run(Query query, CompiledQuery compiled, QueryScope scope, IReadOnlyList<QueryRow> rows)
    {
        var matched = rows.Where(compiled.Matches).ToHashSet();
        var order = Comparer(compiled);

        List<QueryRow> ordered;
        if (compiled.Tree)
        {
            var shown = new HashSet<QueryRow>(matched);
            foreach (var row in matched)
                for (var parent = row.Parent; parent is not null && shown.Add(parent); parent = parent.Parent) { }
            ordered = [];
            void Walk(IEnumerable<QueryRow> level)
            {
                foreach (var row in level.Order(order))
                {
                    ordered.Add(row);
                    Walk(row.Children.Where(shown.Contains));
                }
            }
            Walk(shown.Where(r => r.Parent is null || !shown.Contains(r.Parent)));
        }
        else
        {
            var flat = matched.Order(order);
            // Rows come grouped, so a table can draw each group's header once.
            ordered = compiled.GroupBy is { } g
                ? [.. flat.GroupBy(r => Display(g, r)).OrderBy(x => x.First(), Comparer<QueryRow>.Create((a, b) => CompareValues(Sortable(g, a), Sortable(g, b)))).SelectMany(x => x)]
                : [.. flat];
        }

        var summed = compiled.Columns.Where(c => c.Summed).ToList();
        var groups = compiled.GroupBy is { } group
            ? ordered.Where(matched.Contains).GroupBy(r => GroupValue(Display(group, r)))
                .Select(x => new QueryGroupDto(x.Key, x.Count(),
                    summed.ToDictionary(c => c.Id, c => x.Sum(r => c.Value(r) as decimal? ?? 0))))
                .ToList()
            : null;

        return new QueryResultDto(
            query, QueryFormatter.Format(query, scope.CustomFields),
            [.. compiled.Columns.Select(c => new QueryColumnDto(c.Id, c.Label))],
            [.. ordered.Take(MaxRows).Select(r => new QueryRowDto(
                r.Item.Id, r.Key, r.Item.ParentId, matched.Contains(r),
                compiled.Columns.ToDictionary(c => c.Id, c => WireValue(Display(c, r)))))],
            groups, ordered.Count, ordered.Count > MaxRows);
    }

    /// <summary>A field's value as a result shows it: numbers as numbers, everything else as text, empty as null.</summary>
    /// <summary>
    /// A group's value: the rows' display value as text, a number written as a client reads it from the rows' JSON
    /// (3.50 is "3.5"), so a group and its rows compare equal.
    /// </summary>
    private static string? GroupValue(object? display) => display switch
    {
        null => null,
        decimal d => d.ToString("0.############", CultureInfo.InvariantCulture),
        _ => Convert.ToString(display, CultureInfo.InvariantCulture),
    };

    /// <summary>
    /// A row cell as the client reads it. The cells hold numbers and text side by side, so a number stays a JSON
    /// number instead of the decimal string the JSON conventions write, which the client could not tell from text.
    /// </summary>
    private static object? WireValue(object? display) => display is decimal d ? (double)d : display;

    /// <summary>What a field sorts by: the shown value (a select's labels), else the stored one.</summary>
    private static object? Sortable(QueryField field, QueryRow row) => field.Display is { } display ? display(row) : field.Value(row);

    public static object? Display(QueryField field, QueryRow row) => Sortable(field, row) switch
    {
        null => null,
        decimal d => d,
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        IEnumerable<string> list => list.Any() ? string.Join(", ", list) : null,
        string s => s.Length == 0 ? null : s,
        var other => Convert.ToString(other, CultureInfo.InvariantCulture),
    };

    /// <summary>The query's sort, then rank and number; empty values last whatever the direction.</summary>
    private static IComparer<QueryRow> Comparer(CompiledQuery compiled) => Comparer<QueryRow>.Create((a, b) =>
    {
        foreach (var (field, descending) in compiled.Sort)
        {
            var result = field.Id == "rank"
                ? string.CompareOrdinal(a.Item.Rank, b.Item.Rank)
                : CompareValues(Sortable(field, a), Sortable(field, b), descending);
            if (field.Id == "rank" && descending) result = -result;
            if (result != 0) return result;
        }
        var rank = string.CompareOrdinal(a.Item.Rank, b.Item.Rank);
        return rank != 0 ? rank : a.Item.Number.CompareTo(b.Item.Number);
    });

    private static int CompareValues(object? a, object? b, bool descending = false) => (a, b) switch
    {
        (null, null) => 0,
        (null, _) => 1,
        (_, null) => -1,
        _ => descending ? -QueryCompiler.Compare(a, b) : QueryCompiler.Compare(a, b),
    };
}
