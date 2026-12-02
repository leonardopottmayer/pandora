using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByTag;

/// <remarks>The category filter is not applied: tags cut across categories.</remarks>
public sealed record GetSpendingByTagInput(Guid UserId, LedgerFilter Filter, DateOnly From, DateOnly To);

/// <summary>
/// What was spent per tag in a period, largest first. A purchase with two tags counts in both, and untagged
/// purchases are left out, so the tags do not add up to the total spending.
/// </summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetSpendingByTagQuery(GetSpendingByTagInput input) : QueryBase<GetSpendingByTagInput, IReadOnlyList<TagAmountDto>>(input);
