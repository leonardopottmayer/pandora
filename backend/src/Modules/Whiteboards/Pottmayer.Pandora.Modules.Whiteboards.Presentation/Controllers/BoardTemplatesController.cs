using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.Templates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>
/// The templates a board starts from (spec Q6): the built-in ones and the user's. A user's template is a board: it is
/// opened, renamed and deleted through the board endpoints.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/templates")]
public sealed class BoardTemplatesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<BoardTemplateDto>>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => (await sender.Send(new GetTemplatesQuery(new GetTemplatesInput(userContextAccessor.Context.User!.Id)), ct)).ToActionResult(errorMapper);
}
