using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAccountBalances;

public sealed record GetAccountBalancesInput(Guid UserId, string Currency, DateOnly Until, int Months);

/// <summary>
/// The posted balance of each account in the currency at the end of each month ending in <c>Until</c>'s month.
/// Archived accounts appear only while they held money in the period.
/// </summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetAccountBalancesQuery(GetAccountBalancesInput input) : QueryBase<GetAccountBalancesInput, AccountBalancesDto>(input);
