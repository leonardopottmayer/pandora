using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCashFlow;

public sealed class GetCashFlowQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetCashFlowQuery, IReadOnlyList<CashFlowMonthDto>>
{
    protected override async Task<Result<IReadOnlyList<CashFlowMonthDto>>> HandleAsync(GetCashFlowQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Months(input.Until, input.Months);
        if (LedgerAnalytics.Validate(input.Filter, from, to) is { } error)
            return Fail(error);

        var rows = await LedgerAnalytics.LoadAsync(factory, input.UserId, input.Filter, from, to, ct);
        var byMonth = rows.ToLookup(r => new DateOnly(r.OccurredOn.Year, r.OccurredOn.Month, 1));

        return Ok(LedgerAnalytics.MonthStarts(input.Until, input.Months)
            .Select(m => new CashFlowMonthDto(m.ToString("yyyy-MM"), byMonth[m].Sum(r => r.Earned), byMonth[m].Sum(r => r.Spent)))
            .ToList());
    }
}
