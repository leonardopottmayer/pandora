using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveFinancesPreferences;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinancesPreferences;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Controllers;

[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/finances/preferences")]
public sealed class FinancesPreferencesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    /// <summary>The user's Finances preferences; the defaults when never saved.</summary>
    [HttpGet]
    [ProducesEnvelope<FinancesPreferencesDto>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetFinancesPreferencesQuery(new GetFinancesPreferencesInput(UserId)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPut]
    [ProducesEnvelope<FinancesPreferencesDto>]
    public async Task<IActionResult> SaveAsync([FromBody] SaveFinancesPreferencesRequest body, CancellationToken ct)
    {
        var result = await sender.Send(new SaveFinancesPreferencesCommand(new SaveFinancesPreferencesInput(UserId, body.ReadReceiptsWithAi)), ct);
        return result.ToActionResult(errorMapper);
    }

    private Guid UserId => userContextAccessor.Context.User!.Id;

    public sealed record SaveFinancesPreferencesRequest(bool ReadReceiptsWithAi);
}
