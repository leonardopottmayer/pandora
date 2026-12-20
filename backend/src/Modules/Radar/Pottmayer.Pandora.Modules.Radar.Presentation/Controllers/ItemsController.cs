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
using Pottmayer.Pandora.Modules.Radar.Application.Commands.MarkItem;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.SaveToNotes;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetItems;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Controllers;

/// <summary>The feed and the user's marks on its items.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/radar")]
public sealed class ItemsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <param name="showHidden">Also the items the filter stopped and those under the radar's thresholds.</param>
    /// <param name="releases">Only releases (R5): `github-releases` items and items tagged `release`.</param>
    [HttpGet("items")]
    [ProducesEnvelope<IReadOnlyList<FeedItemDto>>]
    public async Task<IActionResult> GetAsync(
        [FromQuery] Guid? radarId, [FromQuery] Guid? sourceId, [FromQuery] string? tag, [FromQuery] bool unread = false,
        [FromQuery] bool saved = false, [FromQuery] bool showHidden = false, [FromQuery] int skip = 0, [FromQuery] int take = 50,
        [FromQuery] bool releases = false, CancellationToken ct = default)
        => (await sender.Send(new GetItemsQuery(new GetItemsInput(UserId, radarId, sourceId, tag, unread, saved, showHidden, skip, take, releases)), ct))
            .ToActionResult(errorMapper);

    /// <summary>R5: the item goes to the Notes inbox and is saved.</summary>
    [HttpPost("items/{id:guid}/notes")]
    [ProducesEnvelope<SavedToNotesDto>]
    public async Task<IActionResult> SaveToNotesAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SaveToNotesCommand(new SaveToNotesInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>The id is the item in its radar (<see cref="FeedItemDto.Id"/>).</summary>
    [HttpPatch("items/{id:guid}")]
    [ProducesEnvelope<FeedItemDto>]
    public async Task<IActionResult> MarkAsync(Guid id, MarkItemRequest r, CancellationToken ct)
        => (await sender.Send(new MarkItemCommand(new MarkItemInput(
            UserId, id, r.Feedback == "none" ? null : r.Feedback, r.Feedback == "none", r.Saved, r.Read)), ct)).ToActionResult(errorMapper);
}
