using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBurndown;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetCumulativeFlow;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboards;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLeadCycle;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetRoadmap;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSavedQueries;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetTrend;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetVelocity;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQuery;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQueryChart;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// Dashboards and the roadmap as MCP tools. projects_get_dashboard runs every widget's report, so an agent reads a
/// dashboard as numbers in one call, the same numbers the screen draws.
/// </summary>
[McpServerToolType]
public sealed class DashboardTools(
    ISender sender, IUserContextAccessor<UserData> userContextAccessor, IEffectiveTimeZoneResolver zones, TimeProvider timeProvider)
{
    private const string KeyHint = "The project key, such as PAN.";

    private const string WidgetsHint =
        "The whole widget list: [{ id?, kind, title?, x (0-11), y (>= 0), w (1-12, x + w <= 12), h (1-8), config }], at most 30. Kinds and config: " +
        "burndown / burnup { iterationId | releaseId | current: true, metric? }; velocity { count?, metric? }; " +
        "cumulative-flow { days? (7-366), levelId?, savedQueryId? }; lead-cycle { days?, levelId?, savedQueryId? }; trend { weeks? (1-52), savedQueryId? }; " +
        "query-chart { savedQueryId, chart (pie, bar, stacked-bar, pivot, trend), groupBy, splitBy?, aggregate? (count, sum:<number field>), days? }; " +
        "query-count { savedQueryId }; query-list { savedQueryId, limit? (1-50) }. metric is points, hours or count. " +
        "A shared dashboard needs shared saved queries.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_list_dashboards", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the caller's dashboards in a project and the ones other members shared.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<DashboardSummaryDto>> ListDashboardsAsync([Description(KeyHint)] string key, CancellationToken ct = default) =>
        (await sender.Send(new GetDashboardsQuery(new GetDashboardsInput(UserId, key)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_dashboard", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a dashboard with each widget's numbers: the report it shows (burndown, velocity, flow, lead/cycle, trend, query chart), the count or the rows of its saved query. A widget that cannot run (its saved query was deleted) carries an error instead.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<DashboardDataDto> GetDashboardAsync([Description(KeyHint)] string key, Guid dashboardId, CancellationToken ct = default)
    {
        var dashboard = (await sender.Send(new GetDashboardQuery(new GetDashboardInput(UserId, key, dashboardId)), ct)).Unwrap();
        var (_, today) = await QueryRunner.ClockAsync(zones, timeProvider, UserId, ct);
        var data = new List<WidgetDataDto>();
        foreach (var widget in dashboard.Widgets)
        {
            var (value, error) = await WidgetDataAsync(key, widget, today, ct);
            data.Add(new WidgetDataDto(widget.Id, widget.Kind, value, error));
        }
        return new DashboardDataDto(dashboard, data);
    }

    [McpServerTool(Name = "projects_create_dashboard", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a dashboard for the caller. Names are unique per owner; shared dashboards are listed to every member.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<DashboardDto> CreateDashboardAsync(
        [Description(KeyHint)] string key, string name, bool isShared = false, [Description(WidgetsHint)] JsonElement? widgets = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateDashboardCommand(new CreateDashboardInput(UserId, key, name, isShared, ReadWidgets(widgets) ?? [])), ct)).Unwrap();

    [McpServerTool(Name = "projects_update_dashboard", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes one of the caller's dashboards; only the arguments given change. widgets replaces the whole list (keep a widget's id to keep it).")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<DashboardDto> UpdateDashboardAsync(
        [Description(KeyHint)] string key, Guid dashboardId, string? name = null, bool? isShared = null,
        [Description(WidgetsHint)] JsonElement? widgets = null, CancellationToken ct = default)
    {
        var current = (await sender.Send(new GetDashboardQuery(new GetDashboardInput(UserId, key, dashboardId)), ct)).Unwrap();
        return (await sender.Send(new UpdateDashboardCommand(new UpdateDashboardInput(
            UserId, key, dashboardId, name ?? current.Name, isShared ?? current.IsShared, ReadWidgets(widgets) ?? current.Widgets)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_delete_dashboard", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a dashboard: the caller's own, or as a project admin one someone shared.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<bool> DeleteDashboardAsync([Description(KeyHint)] string key, Guid dashboardId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteDashboardCommand(new DeleteDashboardInput(UserId, key, dashboardId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_roadmap", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The roadmap: a backlog level's items (the first portfolio level by default) with start and end dates (target, else due), the predecessor links between them, and the releases with their target dates. from/to (yyyy-MM-dd) keep the bars that overlap; items without dates always come.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<RoadmapDto> GetRoadmapAsync(
        [Description(KeyHint)] string key, Guid? levelId = null, DateOnly? from = null, DateOnly? to = null, CancellationToken ct = default) =>
        (await sender.Send(new GetRoadmapQuery(new GetRoadmapInput(UserId, key, levelId, from, to)), ct)).Unwrap();

    private static IReadOnlyList<DashboardWidget>? ReadWidgets(JsonElement? widgets) =>
        widgets is { ValueKind: not JsonValueKind.Null } w ? QueryJson.Read<List<DashboardWidget>>(w) : null;

    /// <summary>The numbers a widget shows, from the same reports the screen calls.</summary>
    private async Task<(object? Data, string? Error)> WidgetDataAsync(string key, DashboardWidget widget, DateOnly today, CancellationToken ct)
    {
        var c = widget.Config;
        DateOnly? Since(string name, int defaultCount, int daysEach = 1) =>
            today.AddDays(1 - (DashboardRules.Int(c, name) ?? defaultCount) * daysEach);

        switch (widget.Kind)
        {
            case DashboardWidget.Burndown or DashboardWidget.Burnup:
                return Read(await sender.Send(new GetBurndownQuery(new GetBurndownInput(
                    UserId, key, DashboardRules.Guid(c, "iterationId"), DashboardRules.Guid(c, "releaseId"), DashboardRules.String(c, "metric"),
                    c.TryGetProperty("current", out var current) && current.ValueKind == JsonValueKind.True)), ct));
            case DashboardWidget.Velocity:
                return Read(await sender.Send(new GetVelocityQuery(new GetVelocityInput(
                    UserId, key, DashboardRules.Int(c, "count"), DashboardRules.String(c, "metric"))), ct));
            case DashboardWidget.CumulativeFlow:
                return Read(await sender.Send(new GetCumulativeFlowQuery(new GetCumulativeFlowInput(
                    UserId, key, Since("days", 30), today, DashboardRules.Guid(c, "levelId"), DashboardRules.Guid(c, "savedQueryId"))), ct));
            case DashboardWidget.LeadCycle:
                return Read(await sender.Send(new GetLeadCycleQuery(new GetLeadCycleInput(
                    UserId, key, Since("days", 90), today, DashboardRules.Guid(c, "levelId"), DashboardRules.Guid(c, "savedQueryId"))), ct));
            case DashboardWidget.Trend:
                return Read(await sender.Send(new GetTrendQuery(new GetTrendInput(
                    UserId, key, Since("weeks", 12, 7), today, DashboardRules.Guid(c, "savedQueryId"), null)), ct));
            case DashboardWidget.QueryChart:
                return Read(await sender.Send(new RunQueryChartQuery(new RunQueryChartInput(
                    UserId, key, DashboardRules.Guid(c, "savedQueryId"), null, null, DashboardRules.String(c, "chart") ?? string.Empty,
                    DashboardRules.String(c, "groupBy"), DashboardRules.String(c, "splitBy"), DashboardRules.String(c, "aggregate"),
                    DashboardRules.Int(c, "days") is null ? null : Since("days", 30), null)), ct));
            default:
                var saved = (await sender.Send(new GetSavedQueriesQuery(new GetSavedQueriesInput(UserId, key)), ct)).Unwrap()
                    .FirstOrDefault(q => q.Id == DashboardRules.Guid(c, "savedQueryId"));
                if (saved is null) return (null, "Queries.NotFound: The saved query was not found.");
                var run = await sender.Send(new RunQueryQuery(new RunQueryInput(UserId, key, saved.Query, null)), ct);
                if (run.IsFailure) return Read(run);
                return widget.Kind == DashboardWidget.QueryCount
                    ? (new { total = run.Value!.Total }, null)
                    : (new { total = run.Value!.Total, columns = run.Value.Columns, rows = run.Value.Rows.Take(DashboardRules.Int(c, "limit") ?? 10) }, null);
        }
    }

    private static (object? Data, string? Error) Read<T>(Result<T> result) where T : notnull =>
        result.IsFailure ? (null, string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Message}"))) : (result.Value, null);
}
