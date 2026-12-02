using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByCategory;

/// <param name="ParentId">Null: totals per root category. Set: that category's subcategories (and its own entries).</param>
public sealed record GetSpendingByCategoryInput(Guid UserId, LedgerFilter Filter, DateOnly From, DateOnly To, Guid? ParentId);

/// <summary>What was spent per category in a period, largest first; a subcategory sums into its parent.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetSpendingByCategoryQuery(GetSpendingByCategoryInput input)
    : QueryBase<GetSpendingByCategoryInput, IReadOnlyList<CategoryAmountDto>>(input);
