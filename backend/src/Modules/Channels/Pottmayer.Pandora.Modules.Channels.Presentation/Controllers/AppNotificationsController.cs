using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.DeleteAppNotification;
using Pottmayer.Pandora.Modules.Channels.Application.Commands.MarkAppNotificationsRead;
using Pottmayer.Pandora.Modules.Channels.Application.Dtos;
using Pottmayer.Pandora.Modules.Channels.Application.Queries.GetAppNotifications;
using Pottmayer.Pandora.Modules.Channels.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Channels.Presentation.Controllers;

/// <summary>The bell: the user's notifications in the app. Changes also arrive on the event stream.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/channels/app-notifications")]
public sealed class AppNotificationsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    /// <summary>Newest first; pass the last one's <c>createdAt</c> as <c>before</c> for the next page.</summary>
    [HttpGet]
    [ProducesEnvelope<AppNotificationPageDto>]
    public async Task<IActionResult> GetAsync(
        [FromQuery] DateTimeOffset? before, [FromQuery] int take = 20, CancellationToken ct = default)
    {
        var result = await sender.Send(new GetAppNotificationsQuery(new GetAppNotificationsInput(UserId, before, take)), ct);
        return result.ToActionResult(errorMapper);
    }

    /// <summary>Marks these notifications as read; answers the unread count left.</summary>
    [HttpPost("read")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> ReadAsync([FromBody] MarkAppNotificationsReadRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new MarkAppNotificationsReadCommand(new MarkAppNotificationsReadInput(UserId, body.Ids)), ct);
        return result.ToActionResult(errorMapper);
    }

    /// <summary>Marks every notification as read.</summary>
    [HttpPost("read-all")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> ReadAllAsync(CancellationToken ct)
    {
        var result = await sender.Send(new MarkAppNotificationsReadCommand(new MarkAppNotificationsReadInput(UserId, null)), ct);
        return result.ToActionResult(errorMapper);
    }

    /// <summary>Deletes one notification; answers the unread count left.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteAppNotificationCommand(new DeleteAppNotificationInput(UserId, id)), ct);
        return result.ToActionResult(errorMapper);
    }

    private Guid UserId => userContextAccessor.Context.User!.Id;
}
