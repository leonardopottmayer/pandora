using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveChartView;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCashFlow;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCategoryTrend;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetChartViews;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByCategory;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingPace;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Controllers;

/// <summary>The sums behind the chart cards. Every chart is in one currency and may be narrowed to some places and categories.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/finances/analytics")]
public sealed class AnalyticsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private const int DefaultMonths = 12;

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet("spending")]
    public async Task<IActionResult> SpendingAsync(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? parentId,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        [FromQuery] Guid[]? categoryIds = null, CancellationToken ct = default)
        => (await sender.Send(new GetSpendingByCategoryQuery(new GetSpendingByCategoryInput(
            UserId, Filter(currency, accountIds, cardIds, categoryIds), from, to, parentId)), ct)).ToActionResult(errorMapper);

    [HttpGet("spending/pace")]
    public async Task<IActionResult> PaceAsync(
        [FromQuery] DateOnly month,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        [FromQuery] Guid[]? categoryIds = null, CancellationToken ct = default)
        => (await sender.Send(new GetSpendingPaceQuery(new GetSpendingPaceInput(
            UserId, Filter(currency, accountIds, cardIds, categoryIds), month)), ct)).ToActionResult(errorMapper);

    [HttpGet("spending/monthly")]
    public async Task<IActionResult> CategoryTrendAsync(
        [FromQuery] Guid categoryId, [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        CancellationToken ct = default)
        => (await sender.Send(new GetCategoryTrendQuery(new GetCategoryTrendInput(
            UserId, Filter(currency, accountIds, cardIds, [categoryId]), until, months)), ct)).ToActionResult(errorMapper);

    [HttpGet("cash-flow")]
    public async Task<IActionResult> CashFlowAsync(
        [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        [FromQuery] Guid[]? categoryIds = null, CancellationToken ct = default)
        => (await sender.Send(new GetCashFlowQuery(new GetCashFlowInput(
            UserId, Filter(currency, accountIds, cardIds, categoryIds), until, months)), ct)).ToActionResult(errorMapper);

    [HttpGet("views")]
    public async Task<IActionResult> ViewsAsync(CancellationToken ct)
        => (await sender.Send(new GetChartViewsQuery(new GetChartViewsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPut("views/{cardKey}")]
    public async Task<IActionResult> SaveViewAsync(string cardKey, [FromBody] SaveChartViewRequest request, CancellationToken ct)
        => (await sender.Send(new SaveChartViewCommand(new SaveChartViewInput(UserId, cardKey, request.View, request.Collapsed)), ct))
            .ToActionResult(errorMapper);

    private static LedgerFilter Filter(string currency, Guid[]? accountIds, Guid[]? cardIds, Guid[]? categoryIds)
        => new(currency, accountIds ?? [], cardIds ?? [], categoryIds ?? []);
}
