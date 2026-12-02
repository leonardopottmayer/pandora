using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetMonthForecast;

/// <param name="Today">The user's today (their time zone): where realized ends and the projection starts.</param>
public sealed record GetMonthForecastInput(Guid UserId, string Currency, DateOnly Month, DateOnly Today);

/// <summary>
/// Where the accounts in the currency close the month: the posted balance, plus scheduled entries, the account
/// recurrences still to come, minus the statements still to pay that fall due in the month.
/// </summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetMonthForecastQuery(GetMonthForecastInput input) : QueryBase<GetMonthForecastInput, MonthForecastDto>(input);
