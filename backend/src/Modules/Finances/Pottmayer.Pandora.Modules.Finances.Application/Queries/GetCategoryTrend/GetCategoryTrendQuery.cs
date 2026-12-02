using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCategoryTrend;

/// <param name="Filter">Its <c>CategoryIds</c> holds the category followed.</param>
public sealed record GetCategoryTrendInput(Guid UserId, LedgerFilter Filter, DateOnly Until, int Months);

/// <summary>A category's spending month by month (subcategories included), with the monthly average.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetCategoryTrendQuery(GetCategoryTrendInput input) : QueryBase<GetCategoryTrendInput, CategoryTrendDto>(input);
