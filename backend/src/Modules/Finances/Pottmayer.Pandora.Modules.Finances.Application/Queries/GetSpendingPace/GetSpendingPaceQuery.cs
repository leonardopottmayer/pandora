using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingPace;

public sealed record GetSpendingPaceInput(Guid UserId, LedgerFilter Filter, DateOnly Month);

/// <summary>Spending accumulated day by day in <c>Month</c> and in the month before it.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetSpendingPaceQuery(GetSpendingPaceInput input) : QueryBase<GetSpendingPaceInput, SpendingPaceDto>(input);
