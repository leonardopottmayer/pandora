using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// Checks each widget's config against its kind and the project: ranges, and that the sprint, release, level or saved
/// query it points at exists. On a shared dashboard a saved query must be shared too, or the members could not run it.
/// A saved query deleted later is not checked here: the widget shows it as unavailable.
/// </summary>
public static class DashboardRules
{
    private static readonly string[] Metrics = [Reports.Points, Reports.Hours, Reports.Count];
    private static readonly string[] Charts = ["pie", "bar", "stacked-bar", "pivot", "trend"];

    public static async Task<Error?> CheckAsync(
        IDataContext ctx, Project project, Guid userId, bool isShared, IReadOnlyList<DashboardWidget> widgets, CancellationToken ct)
    {
        if (widgets.Count == 0) return null;
        var iterations = await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(project.Id, ct);
        var releases = await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(project.Id, ct);
        var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, ct);
        var queries = (await ctx.AcquireRepository<ISavedQueryRepository>().ListVisibleAsync(project.Id, userId, ct)).ToDictionary(q => q.Id);

        for (var i = 0; i < widgets.Count; i++)
        {
            var w = widgets[i];
            var c = w.Config;
            string? reason = w.Kind switch
            {
                DashboardWidget.Burndown or DashboardWidget.Burnup =>
                    new[] { Has(c, "iterationId"), Has(c, "releaseId"), Bool(c, "current") }.Count(x => x) != 1
                        ? "give one of iterationId, releaseId or current"
                    : Guid(c, "iterationId") is { } it && !iterations.Any(x => x.Id == it && x.IsSprint) ? "its sprint was not found"
                    : Guid(c, "releaseId") is { } r && releases.All(x => x.Id != r) ? "its release was not found"
                    : Metric(c),
                DashboardWidget.Velocity => Range(c, "count", 1, 20) ?? Metric(c),
                DashboardWidget.CumulativeFlow or DashboardWidget.LeadCycle =>
                    Range(c, "days", w.Kind == DashboardWidget.CumulativeFlow ? 7 : 1, Reports.MaxDays) ?? Level(c) ?? Query(c, false),
                DashboardWidget.Trend => Range(c, "weeks", 1, 52) ?? Query(c, false),
                DashboardWidget.QueryChart =>
                    Query(c, true)
                    ?? (String(c, "chart") is { } chart && Charts.Contains(chart) ? null : "chart must be pie, bar, stacked-bar, pivot or trend")
                    ?? (String(c, "chart") != "trend" && String(c, "groupBy") is null ? "it needs a groupBy" : null)
                    ?? Range(c, "days", 1, Reports.MaxDays),
                DashboardWidget.QueryCount => Query(c, true),
                DashboardWidget.QueryList => Query(c, true) ?? Range(c, "limit", 1, 50),
                _ => null,
            };
            if (reason is not null) return DashboardErrors.InvalidWidget(w.Label(i), reason);
        }
        return null;

        string? Level(JsonElement c) =>
            Guid(c, "levelId") is { } l && levels.All(x => x.Id != l) ? "its backlog level was not found" : null;

        string? Query(JsonElement c, bool required)
        {
            if (Guid(c, "savedQueryId") is not { } id) return required ? "it needs a savedQueryId" : null;
            if (!queries.TryGetValue(id, out var saved)) return "its saved query was not found";
            return isShared && !saved.IsShared ? "a shared dashboard needs a shared saved query" : null;
        }
    }

    private static string? Metric(JsonElement c) =>
        String(c, "metric") is { } m && !Metrics.Contains(m) ? "metric must be points, hours or count" : null;

    private static string? Range(JsonElement c, string name, int min, int max)
    {
        if (!c.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n) && n >= min && n <= max
            ? null
            : $"{name} must be between {min} and {max}";
    }

    private static bool Has(JsonElement c, string name) => c.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null;

    private static bool Bool(JsonElement c, string name) => c.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    public static string? String(JsonElement c, string name) =>
        c.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;

    public static Guid? Guid(JsonElement c, string name) =>
        c.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && System.Guid.TryParse(v.GetString(), out var id) ? id : null;

    public static int? Int(JsonElement c, string name) =>
        c.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
}
