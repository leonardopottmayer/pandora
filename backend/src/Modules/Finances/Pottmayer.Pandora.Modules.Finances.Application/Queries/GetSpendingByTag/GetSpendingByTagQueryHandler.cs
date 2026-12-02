using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSpendingByTag;

public sealed class GetSpendingByTagQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetSpendingByTagQuery, IReadOnlyList<TagAmountDto>>
{
    protected override async Task<Result<IReadOnlyList<TagAmountDto>>> HandleAsync(GetSpendingByTagQuery request, CancellationToken ct)
    {
        var input = request.Input;
        if (LedgerAnalytics.Validate(input.Filter, input.From, input.To) is { } error)
            return Fail(error);

        var sums = await factory.ExecuteAsync(FinancesModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ILedgerAnalyticsReader>().SumByTagAsync(
                input.UserId, input.Filter.Currency, input.From, input.To,
                new LedgerPlaces(input.Filter.AccountIds, input.Filter.CardIds), token),
            cancellationToken: ct);

        return Ok(sums
            .GroupBy(s => s.TagId)
            .Select(g => new TagAmountDto(g.Key, g.Sum(s => new ChartRow(default, s.Kind, null, null, s.Amount).Spent)))
            .Where(t => t.Amount > 0)
            .OrderByDescending(t => t.Amount)
            .ToList());
    }
}
