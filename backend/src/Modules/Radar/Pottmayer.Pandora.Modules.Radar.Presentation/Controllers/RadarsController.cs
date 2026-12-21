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
using Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateRadar;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteRadar;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ImportYouTubeSubscriptions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateRadar;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetPlugins;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetRadars;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.PreviewDigest;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Controllers;

/// <summary>The user's radars and the plugins their sources can use.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/radar")]
public sealed class RadarsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet("plugins")]
    [ProducesEnvelope<IReadOnlyList<PluginDto>>]
    public async Task<IActionResult> GetPluginsAsync(CancellationToken ct)
        => (await sender.Send(new GetPluginsQuery(new GetPluginsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpGet("radars")]
    [ProducesEnvelope<IReadOnlyList<RadarDto>>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => (await sender.Send(new GetRadarsQuery(new GetRadarsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost("radars")]
    [ProducesEnvelope<RadarDto>]
    public async Task<IActionResult> CreateAsync(RadarRequest r, CancellationToken ct)
        => (await sender.Send(new CreateRadarCommand(new CreateRadarInput(UserId, ToInput(r))), ct)).ToActionResult(errorMapper);

    [HttpPut("radars/{id:guid}")]
    [ProducesEnvelope<RadarDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, RadarRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateRadarCommand(new UpdateRadarInput(UserId, id, ToInput(r))), ct)).ToActionResult(errorMapper);

    /// <summary>Archives the radar; its sources stop and its items leave the feed's tabs.</summary>
    [HttpDelete("radars/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteRadarCommand(new DeleteRadarInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>The digest this radar would send now, without sending it.</summary>
    [HttpPost("radars/{id:guid}/digest/preview")]
    [ProducesEnvelope<IReadOnlyList<FeedItemDto>>]
    public async Task<IActionResult> PreviewDigestAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new PreviewDigestQuery(new PreviewDigestInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>R5: follows the YouTube channels a Google account (with <c>youtube.readonly</c>) subscribes to.</summary>
    [HttpPost("radars/{id:guid}/import/youtube")]
    [ProducesEnvelope<ImportResultDto>]
    public async Task<IActionResult> ImportYouTubeAsync(Guid id, ImportYouTubeRequest r, CancellationToken ct)
        => (await sender.Send(new ImportYouTubeSubscriptionsCommand(new ImportYouTubeSubscriptionsInput(
            UserId, id, r.AccountId, r.Delivery ?? "digest", r.IntervalMinutes ?? 60)), ct)).ToActionResult(errorMapper);

    private static RadarSettingsInput ToInput(RadarRequest r) => new(
        r.Name, r.Icon, r.Color, r.InterestProfile, r.MustHave, r.Blocked, r.MinRelevance, r.MinQuality, r.GroupStories, r.Briefing,
        r.DigestFrequency, r.DigestTime, r.DigestWeekday, r.DigestMaxItems, r.DiscoveryShare);
}
