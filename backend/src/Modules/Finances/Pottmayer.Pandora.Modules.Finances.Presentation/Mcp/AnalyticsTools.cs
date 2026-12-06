using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetBudget;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetBudgets;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCashFlow;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinanceKpis;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetMonthForecast;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetNetWorth;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByCategory;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTopExpenses;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's budgets and the sums behind the Finances charts, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class AnalyticsTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_get_budgets", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The monthly budgets per category and how each is going in the month.")]
    [RequiresPermission(FinancesPermissions.Budgets.Read)]
    public async Task<BudgetsDto> BudgetsAsync([Description("Any day of the month.")] DateOnly month, [Description("The user's today, for the pace of the current month.")] DateOnly today, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", CancellationToken ct = default) =>
        (await sender.Send(new GetBudgetsQuery(new GetBudgetsInput(UserId, currency, month, today)), ct)).Unwrap();

    [McpServerTool(Name = "finances_set_budget", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets a category's monthly budget from a month on; a null amount removes it.")]
    [RequiresPermission(FinancesPermissions.Budgets.Update)]
    public async Task<bool> SetBudgetAsync(Guid categoryId, [Description("Any day of the month.")] DateOnly month, decimal? amount, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", CancellationToken ct = default) =>
        (await sender.Send(new SetBudgetCommand(new SetBudgetInput(UserId, categoryId, currency, month, amount)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_kpis", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The month's headline numbers: income, expenses, balance and their change.")]
    [RequiresPermission(FinancesPermissions.Analytics.Read)]
    public async Task<FinanceKpisDto> KpisAsync([Description("Any day of the month.")] DateOnly month, [Description("The user's today, for the pace of the current month.")] DateOnly today, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", CancellationToken ct = default) =>
        (await sender.Send(new GetFinanceKpisQuery(new GetFinanceKpisInput(UserId, currency, month, today)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_month_forecast", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Where the month is heading: what is in, what is out and what is still expected.")]
    [RequiresPermission(FinancesPermissions.Analytics.Read)]
    public async Task<MonthForecastDto> ForecastAsync([Description("Any day of the month.")] DateOnly month, [Description("The user's today, for the pace of the current month.")] DateOnly today, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", CancellationToken ct = default) =>
        (await sender.Send(new GetMonthForecastQuery(new GetMonthForecastInput(UserId, currency, month, today)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_spending_by_category", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Expenses per category in [from, to]; parentId drills into the children of a category.")]
    [RequiresPermission(FinancesPermissions.Analytics.Read)]
    public async Task<IReadOnlyList<CategoryAmountDto>> SpendingAsync(
        DateOnly from, DateOnly to, Guid? parentId = null, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", IReadOnlyList<Guid>? accountIds = null, IReadOnlyList<Guid>? cardIds = null, IReadOnlyList<Guid>? categoryIds = null, CancellationToken ct = default) =>
        (await sender.Send(new GetSpendingByCategoryQuery(new GetSpendingByCategoryInput(UserId, new LedgerFilter(currency, accountIds ?? [], cardIds ?? [], categoryIds ?? []), from, to, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_cash_flow", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Income and expenses per month, for the months up to until.")]
    [RequiresPermission(FinancesPermissions.Analytics.Read)]
    public async Task<IReadOnlyList<CashFlowMonthDto>> CashFlowAsync(
        DateOnly until, int months = 12, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", IReadOnlyList<Guid>? accountIds = null, IReadOnlyList<Guid>? cardIds = null, IReadOnlyList<Guid>? categoryIds = null, CancellationToken ct = default) =>
        (await sender.Send(new GetCashFlowQuery(new GetCashFlowInput(UserId, new LedgerFilter(currency, accountIds ?? [], cardIds ?? [], categoryIds ?? []), until, months)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_top_expenses", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The biggest expenses in [from, to].")]
    [RequiresPermission(FinancesPermissions.Analytics.Read)]
    public async Task<IReadOnlyList<TopExpenseDto>> TopExpensesAsync(DateOnly from, DateOnly to, int limit = 10, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", IReadOnlyList<Guid>? accountIds = null, IReadOnlyList<Guid>? cardIds = null, CancellationToken ct = default) =>
        (await sender.Send(new GetTopExpensesQuery(new GetTopExpensesInput(UserId, new LedgerFilter(currency, accountIds ?? [], cardIds ?? [], []), from, to, limit)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_net_worth", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Net worth per month (accounts, investments and card debt), for the months up to until.")]
    [RequiresPermission(FinancesPermissions.Analytics.Read)]
    public async Task<IReadOnlyList<NetWorthMonthDto>> NetWorthAsync(DateOnly until, int months = 12, [Description("ISO 4217 code; sums are in this currency.")] string currency = "BRL", CancellationToken ct = default) =>
        (await sender.Send(new GetNetWorthQuery(new GetNetWorthInput(UserId, currency, until, months)), ct)).Unwrap();
}
