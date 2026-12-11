using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DuplicateDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboard;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboards;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetRoadmap;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>
/// Dashboards (a grid of report and query widgets, personal or shared) and the roadmap. Every member may create
/// dashboards; only a dashboard's owner changes it, and its owner or an admin deletes it. Widgets read their numbers
/// from the report routes.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}")]
public sealed class DashboardsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>The caller's dashboards and the ones others shared.</summary>
    [HttpGet("dashboards")]
    [ProducesEnvelope<IReadOnlyList<DashboardSummaryDto>>]
    public async Task<IActionResult> ListAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetDashboardsQuery(new GetDashboardsInput(UserId, key)), ct)).ToActionResult(errorMapper);

    [HttpGet("dashboards/{id:guid}")]
    [ProducesEnvelope<DashboardDto>]
    public async Task<IActionResult> GetAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new GetDashboardQuery(new GetDashboardInput(UserId, key, id)), ct)).ToActionResult(errorMapper);

    [HttpPost("dashboards")]
    [ProducesEnvelope<DashboardDto>]
    public async Task<IActionResult> CreateAsync(string key, DashboardRequest r, CancellationToken ct)
        => (await sender.Send(new CreateDashboardCommand(new CreateDashboardInput(UserId, key, r.Name ?? string.Empty, r.IsShared, r.Widgets ?? [])), ct))
            .ToActionResult(errorMapper);

    /// <summary>Replaces the name, sharing and widgets (the whole list); owner only.</summary>
    [HttpPut("dashboards/{id:guid}")]
    [ProducesEnvelope<DashboardDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid id, DashboardRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateDashboardCommand(new UpdateDashboardInput(UserId, key, id, r.Name ?? string.Empty, r.IsShared, r.Widgets ?? [])), ct))
            .ToActionResult(errorMapper);

    [HttpDelete("dashboards/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteDashboardCommand(new DeleteDashboardInput(UserId, key, id)), ct)).ToActionResult(errorMapper);

    /// <summary>A personal copy of a dashboard the caller sees.</summary>
    [HttpPost("dashboards/{id:guid}/duplicate")]
    [ProducesEnvelope<DashboardDto>]
    public async Task<IActionResult> DuplicateAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new DuplicateDashboardCommand(new DuplicateDashboardInput(UserId, key, id)), ct)).ToActionResult(errorMapper);

    /// <summary>A level's items on a timeline (the first portfolio level by default), their predecessor links and the releases.</summary>
    [HttpGet("roadmap")]
    [ProducesEnvelope<RoadmapDto>]
    public async Task<IActionResult> RoadmapAsync(string key, Guid? levelId, DateOnly? from, DateOnly? to, CancellationToken ct)
        => (await sender.Send(new GetRoadmapQuery(new GetRoadmapInput(UserId, key, levelId, from, to)), ct)).ToActionResult(errorMapper);
}
