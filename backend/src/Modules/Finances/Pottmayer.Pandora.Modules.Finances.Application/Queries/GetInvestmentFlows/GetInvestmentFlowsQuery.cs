using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentFlows;

public sealed record GetInvestmentFlowsInput(Guid UserId, string Currency, DateOnly Until, int Months);

/// <summary>Per month ending in <c>Until</c>'s month: what was bought, redeemed and received as income in the currency's accounts.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetInvestmentFlowsQuery(GetInvestmentFlowsInput input) : QueryBase<GetInvestmentFlowsInput, IReadOnlyList<InvestmentFlowMonthDto>>(input);
