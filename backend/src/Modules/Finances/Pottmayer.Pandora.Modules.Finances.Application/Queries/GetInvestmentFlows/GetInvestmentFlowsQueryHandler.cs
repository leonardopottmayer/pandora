using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentFlows;

public sealed class GetInvestmentFlowsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetInvestmentFlowsQuery, IReadOnlyList<InvestmentFlowMonthDto>>
{
    protected override async Task<Result<IReadOnlyList<InvestmentFlowMonthDto>>> HandleAsync(GetInvestmentFlowsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Months(input.Until, input.Months);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);

        var portfolio = await factory.ExecuteAsync(FinancesModule.DatabaseKey,
            (ctx, token) => Portfolio.LoadAsync(ctx, input.UserId, input.Currency, token), cancellationToken: ct);

        // What moved cash, by the ledger entry it created: a buy is a contribution, a sale/redemption/maturity a redemption.
        var moved = portfolio.Movements.SelectMany(g => g)
            .Where(m => m.OccurredOn >= from && m.OccurredOn <= to && m.NetAmount is not null)
            .ToLookup(m => new DateOnly(m.OccurredOn.Year, m.OccurredOn.Month, 1));

        IReadOnlyList<InvestmentFlowMonthDto> months = [.. LedgerAnalytics.MonthStarts(input.Until, input.Months).Select(month =>
        {
            decimal Sum(TransactionKind kind) => moved[month].Where(m => m.LedgerKind == kind).Sum(m => m.NetAmount!.Value);
            return new InvestmentFlowMonthDto(month.ToString("yyyy-MM"),
                Sum(TransactionKind.InvestmentContribution), Sum(TransactionKind.InvestmentRedemption), Sum(TransactionKind.Yield));
        })];
        return Ok(months);
    }
}
