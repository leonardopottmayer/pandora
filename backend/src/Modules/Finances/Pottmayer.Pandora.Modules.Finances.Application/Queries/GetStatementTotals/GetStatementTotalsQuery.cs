using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetStatementTotals;

public sealed record GetStatementTotalsInput(Guid UserId, string Currency, DateOnly Until, int Months);

/// <summary>The total of each statement of the cards in the currency, by reference month, ending in <c>Until</c>'s month.</summary>
[RequiresPermission(FinancesPermissions.Analytics.Read)]
public sealed class GetStatementTotalsQuery(GetStatementTotalsInput input) : QueryBase<GetStatementTotalsInput, IReadOnlyList<StatementTotalDto>>(input);
