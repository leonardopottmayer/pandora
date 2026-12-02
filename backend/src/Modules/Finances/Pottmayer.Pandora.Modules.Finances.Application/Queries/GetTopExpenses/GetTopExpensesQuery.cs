using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTopExpenses;

/// <remarks>The category filter is not applied: the card lists the period's largest purchases wherever they went.</remarks>
public sealed record GetTopExpensesInput(Guid UserId, LedgerFilter Filter, DateOnly From, DateOnly To, int Limit);

/// <summary>The largest posted purchases in a period, largest first.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetTopExpensesQuery(GetTopExpensesInput input) : QueryBase<GetTopExpensesInput, IReadOnlyList<TopExpenseDto>>(input);
