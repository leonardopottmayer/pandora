using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetStatementTotals;

public sealed class GetStatementTotalsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetStatementTotalsQuery, IReadOnlyList<StatementTotalDto>>
{
    protected override async Task<Result<IReadOnlyList<StatementTotalDto>>> HandleAsync(GetStatementTotalsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Months(input.Until, input.Months);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);

        var totals = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var code = CurrencyCode.Create(input.Currency);
            var cardIds = (await ctx.AcquireRepository<ICardRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(c => c.Currency == code)
                .Select(c => c.Id)
                .ToHashSet();
            var statements = await ctx.AcquireRepository<ICardStatementRepository>()
                .GetByReferenceMonthsAsync(input.UserId, from.ToString("yyyy-MM"), to.ToString("yyyy-MM"), token);
            return statements
                .Where(s => cardIds.Contains(s.CardId))
                .OrderBy(s => s.ReferenceMonth)
                .Select(s => new StatementTotalDto(s.Id, s.CardId, s.ReferenceMonth, s.TotalAmount, s.Status.Value))
                .ToList();
        }, cancellationToken: ct);

        return Ok(totals);
    }
}
