using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetBudget;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetBudgets;
using Pottmayer.Pandora.Modules.Finances.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Controllers;

/// <summary>Monthly budgets per expense category, kept as validity periods.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/finances/budgets")]
public sealed class BudgetsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<BudgetsDto>]
    public async Task<IActionResult> GetAsync(
        [FromQuery] DateOnly month, [FromQuery] DateOnly today, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new GetBudgetsQuery(new GetBudgetsInput(UserId, currency, month, today)), ct)).ToActionResult(errorMapper);

    [HttpPut("{categoryId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> SetAsync(
        Guid categoryId, SetBudgetRequest request, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new SetBudgetCommand(new SetBudgetInput(UserId, categoryId, currency, request.Month, request.Amount)), ct))
            .ToActionResult(errorMapper);
}
