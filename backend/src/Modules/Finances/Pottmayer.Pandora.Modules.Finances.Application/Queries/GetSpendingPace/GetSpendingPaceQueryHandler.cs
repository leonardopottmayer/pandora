using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingPace;

public sealed class GetSpendingPaceQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetSpendingPaceQuery, SpendingPaceDto>
{
    protected override async Task<Result<SpendingPaceDto>> HandleAsync(GetSpendingPaceQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Months(input.Month, 2);
        if (LedgerAnalytics.Validate(input.Filter, from, to) is { } error)
            return Fail(error);

        var rows = await LedgerAnalytics.LoadAsync(factory, input.UserId, input.Filter, from, to, ct);
        var current = new DateOnly(input.Month.Year, input.Month.Month, 1);

        return Ok(new SpendingPaceDto(Accumulate(rows, current), Accumulate(rows, current.AddMonths(-1))));
    }

    private static List<decimal> Accumulate(IReadOnlyList<ChartRow> rows, DateOnly monthStart)
    {
        var byDay = rows.Where(r => r.OccurredOn.Year == monthStart.Year && r.OccurredOn.Month == monthStart.Month)
            .ToLookup(r => r.OccurredOn.Day);
        var running = 0m;
        return [.. Enumerable.Range(1, DateTime.DaysInMonth(monthStart.Year, monthStart.Month))
            .Select(day => running += byDay[day].Sum(r => r.Spent))];
    }
}
