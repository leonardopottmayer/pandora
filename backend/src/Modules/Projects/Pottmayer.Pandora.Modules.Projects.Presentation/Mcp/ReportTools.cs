using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBurndown;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetCumulativeFlow;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLeadCycle;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetTrend;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetVelocity;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQueryChart;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// The project's reports as numbers, the same the screen draws: burndown/burnup, velocity, cumulative flow, lead and
/// cycle time, the opened/closed trend and query charts. Days are the caller's, done means the completed category.
/// </summary>
[McpServerToolType]
public sealed class ReportTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KeyHint = "The project key, such as PAN.";
    private const string MetricHint = "points (story points, default), hours (remaining work) or count (items).";
    private const string DateHint = "A date as yyyy-MM-dd.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_get_burndown", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A sprint's or a release's burndown and burnup (give iterationId, releaseId or current = true): per day the remaining, completed and scope work, and the ideal line. Days after today carry only the ideal line.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<BurndownDto> GetBurndownAsync(
        [Description(KeyHint)] string key, Guid? iterationId = null, Guid? releaseId = null, [Description(MetricHint)] string? metric = null,
        [Description("true for the current sprint instead of iterationId.")] bool current = false, CancellationToken ct = default) =>
        (await sender.Send(new GetBurndownQuery(new GetBurndownInput(UserId, key, iterationId, releaseId, metric, current)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_velocity", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The committed (scope on the first day) and completed (on the last day) work of the last closed sprints, oldest first, and their average.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<VelocityDto> GetVelocityAsync(
        [Description(KeyHint)] string key, [Description("How many sprints, 1 to 20; 6 by default.")] int? count = null,
        [Description(MetricHint)] string? metric = null, CancellationToken ct = default) =>
        (await sender.Send(new GetVelocityQuery(new GetVelocityInput(UserId, key, count, metric)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_cumulative_flow", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Items per state category (proposed, in-progress, resolved, completed) per day; 30 days ending today by default. Narrow it to a backlog level or to the items a saved query matches.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<FlowDto> GetCumulativeFlowAsync(
        [Description(KeyHint)] string key, [Description(DateHint)] DateOnly? from = null, [Description(DateHint)] DateOnly? to = null,
        Guid? levelId = null, Guid? savedQueryId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetCumulativeFlowQuery(new GetCumulativeFlowInput(UserId, key, from, to, levelId, savedQueryId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_lead_cycle_time", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lead time (created to completed) and cycle time (first in progress to completed), in days, of the items completed in a range (90 days by default), with p50, p85, p95 and the average.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<LeadCycleDto> GetLeadCycleTimeAsync(
        [Description(KeyHint)] string key, [Description(DateHint)] DateOnly? from = null, [Description(DateHint)] DateOnly? to = null,
        Guid? levelId = null, Guid? savedQueryId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetLeadCycleQuery(new GetLeadCycleInput(UserId, key, from, to, levelId, savedQueryId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_trend", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Per week (from Monday): items opened, closed, and still open at the week's end, of the items a saved query or a query text matches; type = Bug by default (the bugs trend). 12 weeks by default.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<TrendDto> GetTrendAsync(
        [Description(KeyHint)] string key, [Description(DateHint)] DateOnly? from = null, [Description(DateHint)] DateOnly? to = null,
        Guid? savedQueryId = null, [Description("A query text, as projects_run_query takes.")] string? text = null, CancellationToken ct = default) =>
        (await sender.Send(new GetTrendQuery(new GetTrendInput(UserId, key, from, to, savedQueryId, text)), ct)).Unwrap();

    [McpServerTool(Name = "projects_run_query_chart", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A query as chart numbers: give savedQueryId, text or query (exactly one). chart is pie, bar, stacked-bar, pivot or trend. groupBy (and splitBy for stacked-bar and pivot) is a field id such as state, category, type, assignee, priority, tags, iteration, area, release or custom:<fieldId>; aggregate is count or sum:<number field>. trend gives the cumulative flow of the items the query matches now (30 days by default).")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<QueryChartDto> RunQueryChartAsync(
        [Description(KeyHint)] string key, string chart, Guid? savedQueryId = null, string? text = null, JsonElement? query = null,
        string? groupBy = null, string? splitBy = null, string? aggregate = null, [Description(DateHint)] DateOnly? from = null,
        [Description(DateHint)] DateOnly? to = null, CancellationToken ct = default) =>
        (await sender.Send(new RunQueryChartQuery(new RunQueryChartInput(
            UserId, key, savedQueryId, query is { } q ? QueryJson.Read<Query>(q) : null, text, chart, groupBy, splitBy, aggregate, from, to)), ct)).Unwrap();
}
