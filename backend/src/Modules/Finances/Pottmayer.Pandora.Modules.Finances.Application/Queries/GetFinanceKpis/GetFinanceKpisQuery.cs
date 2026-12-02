using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetFinanceKpis;

/// <param name="Month">Any day of the month.</param>
/// <param name="Today">The user's today, which cuts the current month and the one before at the same day.</param>
public sealed record GetFinanceKpisInput(Guid UserId, string Currency, DateOnly Month, DateOnly Today);

/// <summary>The overview's numbers: net worth, the month's spending against the month before, income and the next statement.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetFinanceKpisQuery(GetFinanceKpisInput input) : QueryBase<GetFinanceKpisInput, FinanceKpisDto>(input);
