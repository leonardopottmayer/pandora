using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveChartView;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAccountBalances;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCashFlow;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinanceKpis;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentFlows;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetMonthForecast;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetNetWorth;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetRecurringProgress;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByTag;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetStatementTotals;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTopExpenses;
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
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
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
    [ProducesEnvelope<IReadOnlyList<CategoryAmountDto>>]
    public async Task<IActionResult> SpendingAsync(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? parentId,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        [FromQuery] Guid[]? categoryIds = null, CancellationToken ct = default)
        => (await sender.Send(new GetSpendingByCategoryQuery(new GetSpendingByCategoryInput(
            UserId, Filter(currency, accountIds, cardIds, categoryIds), from, to, parentId)), ct)).ToActionResult(errorMapper);

    [HttpGet("spending/pace")]
    [ProducesEnvelope<SpendingPaceDto>]
    public async Task<IActionResult> PaceAsync(
        [FromQuery] DateOnly month,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        [FromQuery] Guid[]? categoryIds = null, CancellationToken ct = default)
        => (await sender.Send(new GetSpendingPaceQuery(new GetSpendingPaceInput(
            UserId, Filter(currency, accountIds, cardIds, categoryIds), month)), ct)).ToActionResult(errorMapper);

    [HttpGet("spending/monthly")]
    [ProducesEnvelope<CategoryTrendDto>]
    public async Task<IActionResult> CategoryTrendAsync(
        [FromQuery] Guid categoryId, [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        CancellationToken ct = default)
        => (await sender.Send(new GetCategoryTrendQuery(new GetCategoryTrendInput(
            UserId, Filter(currency, accountIds, cardIds, [categoryId]), until, months)), ct)).ToActionResult(errorMapper);

    [HttpGet("cash-flow")]
    [ProducesEnvelope<IReadOnlyList<CashFlowMonthDto>>]
    public async Task<IActionResult> CashFlowAsync(
        [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        [FromQuery] Guid[]? categoryIds = null, CancellationToken ct = default)
        => (await sender.Send(new GetCashFlowQuery(new GetCashFlowInput(
            UserId, Filter(currency, accountIds, cardIds, categoryIds), until, months)), ct)).ToActionResult(errorMapper);

    [HttpGet("spending/tags")]
    [ProducesEnvelope<IReadOnlyList<TagAmountDto>>]
    public async Task<IActionResult> SpendingByTagAsync(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        CancellationToken ct = default)
        => (await sender.Send(new GetSpendingByTagQuery(new GetSpendingByTagInput(
            UserId, Filter(currency, accountIds, cardIds, null), from, to)), ct)).ToActionResult(errorMapper);

    [HttpGet("top-expenses")]
    [ProducesEnvelope<IReadOnlyList<TopExpenseDto>>]
    public async Task<IActionResult> TopExpensesAsync(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] int limit = 10,
        [FromQuery] string currency = "BRL", [FromQuery] Guid[]? accountIds = null, [FromQuery] Guid[]? cardIds = null,
        CancellationToken ct = default)
        => (await sender.Send(new GetTopExpensesQuery(new GetTopExpensesInput(
            UserId, Filter(currency, accountIds, cardIds, null), from, to, limit)), ct)).ToActionResult(errorMapper);

    [HttpGet("balances")]
    [ProducesEnvelope<AccountBalancesDto>]
    public async Task<IActionResult> BalancesAsync(
        [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths, [FromQuery] string currency = "BRL",
        CancellationToken ct = default)
        => (await sender.Send(new GetAccountBalancesQuery(new GetAccountBalancesInput(UserId, currency, until, months)), ct))
            .ToActionResult(errorMapper);

    [HttpGet("statements")]
    [ProducesEnvelope<IReadOnlyList<StatementTotalDto>>]
    public async Task<IActionResult> StatementsAsync(
        [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths, [FromQuery] string currency = "BRL",
        CancellationToken ct = default)
        => (await sender.Send(new GetStatementTotalsQuery(new GetStatementTotalsInput(UserId, currency, until, months)), ct))
            .ToActionResult(errorMapper);

    [HttpGet("recurring")]
    [ProducesEnvelope<RecurringProgressDto>]
    public async Task<IActionResult> RecurringAsync(
        [FromQuery] DateOnly month, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new GetRecurringProgressQuery(new GetRecurringProgressInput(UserId, currency, month)), ct))
            .ToActionResult(errorMapper);

    /// <param name="today">The user's today (their time zone), which cuts the month's spending.</param>
    [HttpGet("kpis")]
    [ProducesEnvelope<FinanceKpisDto>]
    public async Task<IActionResult> KpisAsync(
        [FromQuery] DateOnly month, [FromQuery] DateOnly today, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new GetFinanceKpisQuery(new GetFinanceKpisInput(UserId, currency, month, today)), ct))
            .ToActionResult(errorMapper);

    /// <param name="today">The user's today (their time zone): realized up to it, projected after it.</param>
    [HttpGet("forecast")]
    [ProducesEnvelope<MonthForecastDto>]
    public async Task<IActionResult> ForecastAsync(
        [FromQuery] DateOnly month, [FromQuery] DateOnly today, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new GetMonthForecastQuery(new GetMonthForecastInput(UserId, currency, month, today)), ct))
            .ToActionResult(errorMapper);

    [HttpGet("net-worth")]
    [ProducesEnvelope<IReadOnlyList<NetWorthMonthDto>>]
    public async Task<IActionResult> NetWorthAsync(
        [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new GetNetWorthQuery(new GetNetWorthInput(UserId, currency, until, months)), ct))
            .ToActionResult(errorMapper);

    [HttpGet("investments/flows")]
    [ProducesEnvelope<IReadOnlyList<InvestmentFlowMonthDto>>]
    public async Task<IActionResult> InvestmentFlowsAsync(
        [FromQuery] DateOnly until, [FromQuery] int months = DefaultMonths, [FromQuery] string currency = "BRL", CancellationToken ct = default)
        => (await sender.Send(new GetInvestmentFlowsQuery(new GetInvestmentFlowsInput(UserId, currency, until, months)), ct))
            .ToActionResult(errorMapper);

    [HttpGet("views")]
    [ProducesEnvelope<IReadOnlyList<ChartViewDto>>]
    public async Task<IActionResult> ViewsAsync(CancellationToken ct)
        => (await sender.Send(new GetChartViewsQuery(new GetChartViewsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPut("views/{cardKey}")]
    [ProducesEnvelope<ChartViewDto>]
    public async Task<IActionResult> SaveViewAsync(string cardKey, [FromBody] SaveChartViewRequest request, CancellationToken ct)
        => (await sender.Send(new SaveChartViewCommand(new SaveChartViewInput(UserId, cardKey, request.View, request.Collapsed)), ct))
            .ToActionResult(errorMapper);

    private static LedgerFilter Filter(string currency, Guid[]? accountIds, Guid[]? cardIds, Guid[]? categoryIds)
        => new(currency, accountIds ?? [], cardIds ?? [], categoryIds ?? []);
}
