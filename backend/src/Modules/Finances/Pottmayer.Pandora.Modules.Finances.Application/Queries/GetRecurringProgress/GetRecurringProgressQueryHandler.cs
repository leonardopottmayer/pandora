using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetRecurringProgress;

public sealed class GetRecurringProgressQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetRecurringProgressQuery, RecurringProgressDto>
{
    protected override async Task<Result<RecurringProgressDto>> HandleAsync(GetRecurringProgressQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Month(input.Month);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);

        var (recurrings, posted) = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var code = CurrencyCode.Create(input.Currency);
            var accounts = (await ctx.AcquireRepository<IAccountRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(a => a.Currency == code).Select(a => a.Id).ToHashSet();
            var cards = (await ctx.AcquireRepository<ICardRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(c => c.Currency == code).Select(c => c.Id).ToHashSet();

            var recurrings = (await ctx.AcquireRepository<IRecurringTransactionRepository>().GetAllForUserAsync(input.UserId, token))
                .Where(r => r.Kind == TransactionKind.Expense.Value
                    && ((r.AccountId is { } a && accounts.Contains(a)) || (r.CardId is { } c && cards.Contains(c))))
                .ToList();
            var posted = (await ctx.AcquireRepository<ILedgerAnalyticsReader>().RecurringSumsAsync(input.UserId, from, to, token))
                .ToDictionary(s => s.RecurringTransactionId, s => s.Amount);
            return (recurrings, posted);
        }, cancellationToken: ct);

        var items = recurrings
            .Select(r => new RecurringItemDto(
                r.Id,
                r.Name,
                r.Status == RecurringTransactionStatus.Active ? (r.Amount ?? 0) * LedgerAnalytics.OccurrencesIn(r, from, to).Count : 0,
                posted.GetValueOrDefault(r.Id),
                r.AmountIsEstimate || r.Amount is null))
            .Where(i => i.Expected > 0 || i.Posted > 0)
            .OrderByDescending(i => Math.Max(i.Expected, i.Posted))
            .ToList();

        return Ok(new RecurringProgressDto(items.Sum(i => Math.Max(i.Expected, i.Posted)), items.Sum(i => i.Posted), items));
    }
}
