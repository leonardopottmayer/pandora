using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetRecurringProgress;

/// <param name="Month">Any day of the month.</param>
public sealed record GetRecurringProgressInput(Guid UserId, string Currency, DateOnly Month);

/// <summary>
/// The recurring purchases of a month in one currency (from their account or card): what each is expected to cost,
/// from its amount and its occurrences in the month, and what it already posted. Recurring income is left out.
/// </summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetRecurringProgressQuery(GetRecurringProgressInput input) : QueryBase<GetRecurringProgressInput, RecurringProgressDto>(input);
