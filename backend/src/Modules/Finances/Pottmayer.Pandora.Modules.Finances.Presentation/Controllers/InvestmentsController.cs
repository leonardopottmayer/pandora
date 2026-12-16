using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RefreshQuotes;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Presentation.Requests;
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
[Route("api/v{version:apiVersion}/finances/investments")]
public sealed class InvestmentsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet("summary")]
    [ProducesEnvelope<InvestmentsSummaryDto>]
    public async Task<IActionResult> SummaryAsync(CancellationToken ct)
        => (await sender.Send(new GetInvestmentsSummaryQuery(new GetInvestmentsSummaryInput(UserId)), ct)).ToActionResult(errorMapper);

    /// <summary>Fetches the user's quotes and index rates now and writes their positions' values; once per 15 minutes.</summary>
    [HttpPost("refresh-quotes")]
    [ProducesEnvelope<int>]
    public async Task<IActionResult> RefreshQuotesAsync(CancellationToken ct)
        => (await sender.Send(new RefreshQuotesCommand(new RefreshQuotesInput(UserId)), ct)).ToActionResult(errorMapper);
}
