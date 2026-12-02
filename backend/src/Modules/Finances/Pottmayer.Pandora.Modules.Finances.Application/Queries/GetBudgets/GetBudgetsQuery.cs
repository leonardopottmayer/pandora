using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetBudgets;

public sealed record GetBudgetsInput(Guid UserId, string Currency, DateOnly Month, DateOnly Today);

/// <summary>The month's budgets in one currency, each against what was spent in its category.</summary>
[RequiresPermission(FinancesPermissions.Budgets.Read)]
public sealed class GetBudgetsQuery(GetBudgetsInput input) : QueryBase<GetBudgetsInput, BudgetsDto>(input);
