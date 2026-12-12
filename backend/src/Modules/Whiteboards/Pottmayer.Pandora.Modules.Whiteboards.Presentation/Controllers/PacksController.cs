using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPacks;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>The packs of icons and shapes the user may add to their boards.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/packs")]
public sealed class PacksController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<PackDto>>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => (await sender.Send(new GetPacksQuery(new GetPacksInput(UserId)), ct)).ToActionResult(errorMapper);

    /// <summary>The pack's items with their catalog data; the browser may cache them until the pack's revision changes.</summary>
    [HttpGet("{id:guid}/items")]
    [ProducesEnvelope<IReadOnlyList<PackItemDto>>]
    public async Task<IActionResult> ItemsAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new GetPackItemsQuery(new GetPackItemsInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
