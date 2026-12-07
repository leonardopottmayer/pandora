using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBurndown;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetCumulativeFlow;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLeadCycle;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetTrend;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetVelocity;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQueryChart;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>
/// The project's reports, computed from the items' history (ADR 0007), in the caller's time zone. Any member reads
/// them. Metrics are points (default), hours or count.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/reports")]
public sealed class ReportsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>A sprint's or a release's burndown and burnup: give iterationId, releaseId or current=true (the current sprint).</summary>
    [HttpGet("burndown")]
    [ProducesEnvelope<BurndownDto>]
    public async Task<IActionResult> BurndownAsync(string key, Guid? iterationId, Guid? releaseId, string? metric, bool current, CancellationToken ct)
        => (await sender.Send(new GetBurndownQuery(new GetBurndownInput(UserId, key, iterationId, releaseId, metric, current)), ct)).ToActionResult(errorMapper);

    /// <summary>The last closed sprints (count 1–20, 6 by default).</summary>
    [HttpGet("velocity")]
    [ProducesEnvelope<VelocityDto>]
    public async Task<IActionResult> VelocityAsync(string key, int? count, string? metric, CancellationToken ct)
        => (await sender.Send(new GetVelocityQuery(new GetVelocityInput(UserId, key, count, metric)), ct)).ToActionResult(errorMapper);

    [HttpGet("cumulative-flow")]
    [ProducesEnvelope<FlowDto>]
    public async Task<IActionResult> FlowAsync(string key, DateOnly? from, DateOnly? to, Guid? levelId, Guid? savedQueryId, CancellationToken ct)
        => (await sender.Send(new GetCumulativeFlowQuery(new GetCumulativeFlowInput(UserId, key, from, to, levelId, savedQueryId)), ct)).ToActionResult(errorMapper);

    [HttpGet("lead-cycle")]
    [ProducesEnvelope<LeadCycleDto>]
    public async Task<IActionResult> LeadCycleAsync(string key, DateOnly? from, DateOnly? to, Guid? levelId, Guid? savedQueryId, CancellationToken ct)
        => (await sender.Send(new GetLeadCycleQuery(new GetLeadCycleInput(UserId, key, from, to, levelId, savedQueryId)), ct)).ToActionResult(errorMapper);

    /// <summary>Opened vs closed per week of the items a saved query or a text matches (type = Bug by default).</summary>
    [HttpGet("trend")]
    [ProducesEnvelope<TrendDto>]
    public async Task<IActionResult> TrendAsync(string key, DateOnly? from, DateOnly? to, Guid? savedQueryId, string? text, CancellationToken ct)
        => (await sender.Send(new GetTrendQuery(new GetTrendInput(UserId, key, from, to, savedQueryId, text)), ct)).ToActionResult(errorMapper);

    [HttpPost("query-chart")]
    [ProducesEnvelope<QueryChartDto>]
    public async Task<IActionResult> QueryChartAsync(string key, QueryChartRequest r, CancellationToken ct)
        => (await sender.Send(new RunQueryChartQuery(new RunQueryChartInput(
            UserId, key, r.SavedQueryId, r.Query, r.Text, r.Chart ?? string.Empty, r.GroupBy, r.SplitBy, r.Aggregate, r.From, r.To)), ct)).ToActionResult(errorMapper);
}
