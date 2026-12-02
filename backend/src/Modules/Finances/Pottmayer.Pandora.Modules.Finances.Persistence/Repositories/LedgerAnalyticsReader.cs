using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class LedgerAnalyticsReader(IDataContextAccessor accessor)
    : StandardRepository<Transaction, Guid>(accessor), ILedgerAnalyticsReader
{
    public async Task<IReadOnlyList<LedgerSum>> SumAsync(
        Guid userId, string currency, DateOnly from, DateOnly to, LedgerPlaces places, CancellationToken ct = default)
    {
        var code = CurrencyCode.Create(currency);
        var query = Queryable().Where(t =>
            t.UserId == userId
            && t.Status == TransactionStatus.Posted
            && t.Currency == code
            && t.OccurredOn >= from && t.OccurredOn <= to
            && (t.Kind == TransactionKind.Income || t.Kind == TransactionKind.Expense || t.Kind == TransactionKind.Refund));

        if (!places.IsEverywhere)
        {
            var accountIds = places.AccountIds;
            var cardIds = places.CardIds;
            query = query.Where(t =>
                (t.AccountId != null && accountIds.Contains(t.AccountId.Value))
                || (t.CardId != null && cardIds.Contains(t.CardId.Value)));
        }

        var rows = await query
            .GroupBy(t => new { t.OccurredOn, t.Kind, t.SystemCategoryId, t.UserCategoryId })
            .Select(g => new { g.Key.OccurredOn, g.Key.Kind, g.Key.SystemCategoryId, g.Key.UserCategoryId, Amount = g.Sum(t => t.Amount) })
            .ToListAsync(ct);

        return rows.Select(r => new LedgerSum(r.OccurredOn, r.Kind.Value, r.SystemCategoryId, r.UserCategoryId, r.Amount)).ToList();
    }
}
