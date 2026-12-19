using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Admin.Application.Dtos;
using Pottmayer.Pandora.Modules.Admin.Application.Queries.EvaluateFlags;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Admin.Presentation.Controllers;

/// <summary>
/// The OpenFeature Remote Evaluation Protocol (OFREP) bulk endpoint the web client's OFREP provider
/// calls. The path and the body follow the protocol, not Pandora's routes and envelope: the client's
/// base URL is <c>/api</c>, and the protocol carries its own version.
/// </summary>
[ApiController]
[Authorize]
[ApiVersionNeutral]
[Route("api/ofrep/v1/evaluate")]
public sealed class OfrepController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    /// <summary>Every flag, evaluated for the signed-in user. The request's own context is not needed.</summary>
    [HttpPost("flags")]
    [DisableResponseWrapper]
    [ProducesResponseType<FlagEvaluationsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> EvaluateFlagsAsync(CancellationToken ct)
    {
        var userId = userContextAccessor.Context.User!.Id;
        var result = await sender.Send(new EvaluateFlagsQuery(new EvaluateFlagsInput(userId)), ct);
        return result.IsFailure ? result.ToActionResult(errorMapper) : Ok(new FlagEvaluationsDto(result.Value!));
    }
}
