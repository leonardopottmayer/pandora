using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FollowSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ResolveSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UnfollowSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateSource;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetSources;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Controllers;

/// <summary>The sources the user follows in their radars.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/radar")]
public sealed class SourcesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet("sources")]
    [ProducesEnvelope<IReadOnlyList<SourceDto>>]
    public async Task<IActionResult> GetAsync([FromQuery] Guid? radarId, CancellationToken ct)
        => (await sender.Send(new GetSourcesQuery(new GetSourcesInput(UserId, radarId)), ct)).ToActionResult(errorMapper);

    /// <summary>What a pasted address would follow, before saving it.</summary>
    [HttpPost("sources/resolve")]
    [ProducesEnvelope<ResolvedSourceDto>]
    public async Task<IActionResult> ResolveAsync(ResolveSourceRequest r, CancellationToken ct)
        => (await sender.Send(new ResolveSourceCommand(new ResolveSourceInput(UserId, r.Plugin, r.Values)), ct)).ToActionResult(errorMapper);

    [HttpPost("sources")]
    [ProducesEnvelope<SourceDto>]
    public async Task<IActionResult> FollowAsync(FollowSourceRequest r, CancellationToken ct)
        => (await sender.Send(new FollowSourceCommand(
            new FollowSourceInput(UserId, r.RadarId, r.Plugin, r.Values, r.Filters, r.Delivery, r.IntervalMinutes)), ct)).ToActionResult(errorMapper);

    [HttpPut("sources/{id:guid}")]
    [ProducesEnvelope<SourceDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateSourceRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateSourceCommand(
            new UpdateSourceInput(UserId, id, r.RadarId, r.Name, r.Filters, r.Delivery, r.IntervalMinutes, r.Paused)), ct)).ToActionResult(errorMapper);

    [HttpDelete("sources/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> UnfollowAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new UnfollowSourceCommand(new UnfollowSourceInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>Fetches the source now; returns how many items it added.</summary>
    [HttpPost("sources/{id:guid}/fetch")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> FetchAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new FetchSourceCommand(new FetchSourceInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
