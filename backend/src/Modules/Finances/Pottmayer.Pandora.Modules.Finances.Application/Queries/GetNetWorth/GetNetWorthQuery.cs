using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetNetWorth;

public sealed record GetNetWorthInput(Guid UserId, string Currency, DateOnly Until, int Months);

/// <summary>
/// At the end of each month ending in <c>Until</c>'s month: the posted balance of the accounts in the currency and
/// the value of the investments held in them.
/// </summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetNetWorthQuery(GetNetWorthInput input) : QueryBase<GetNetWorthInput, IReadOnlyList<NetWorthMonthDto>>(input);
