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
        var rows = await Counted(userId, currency, from, to, places)
            .GroupBy(t => new { t.OccurredOn, t.Kind, t.SystemCategoryId, t.UserCategoryId })
            .Select(g => new { g.Key.OccurredOn, g.Key.Kind, g.Key.SystemCategoryId, g.Key.UserCategoryId, Amount = g.Sum(t => t.Amount) })
            .ToListAsync(ct);

        return rows.Select(r => new LedgerSum(r.OccurredOn, r.Kind.Value, r.SystemCategoryId, r.UserCategoryId, r.Amount)).ToList();
    }

    public async Task<IReadOnlyList<TagSum>> SumByTagAsync(
        Guid userId, string currency, DateOnly from, DateOnly to, LedgerPlaces places, CancellationToken ct = default)
    {
        var links = DbContext.Set<TagLink>().Where(l => l.EntityType == TaggableEntityType.Transaction);
        var rows = await Counted(userId, currency, from, to, places)
            .Join(links, t => t.Id, l => l.EntityId, (t, l) => new { l.TagId, t.Kind, t.Amount })
            .GroupBy(x => new { x.TagId, x.Kind })
            .Select(g => new { g.Key.TagId, g.Key.Kind, Amount = g.Sum(x => x.Amount) })
            .ToListAsync(ct);

        return rows.Select(r => new TagSum(r.TagId, r.Kind.Value, r.Amount)).ToList();
    }

    public async Task<IReadOnlyList<CollectionSum>> SumByCollectionAsync(
        Guid userId, IReadOnlyCollection<Guid> collectionIds, CancellationToken ct = default)
    {
        var links = DbContext.Set<CollectionTransaction>().Where(l => collectionIds.Contains(l.CollectionId));
        var rows = await Counted(userId)
            .Join(links, t => t.Id, l => l.TransactionId,
                (t, l) => new { l.CollectionId, t.Currency, t.Kind, t.SystemCategoryId, t.UserCategoryId, t.Amount })
            .GroupBy(x => new { x.CollectionId, x.Currency, x.Kind, x.SystemCategoryId, x.UserCategoryId })
            .Select(g => new { g.Key.CollectionId, g.Key.Currency, g.Key.Kind, g.Key.SystemCategoryId, g.Key.UserCategoryId, Amount = g.Sum(x => x.Amount) })
            .ToListAsync(ct);

        return rows
            .Select(r => new CollectionSum(r.CollectionId, r.Currency.Value, r.Kind.Value, r.SystemCategoryId, r.UserCategoryId, r.Amount))
            .ToList();
    }

    public async Task<IReadOnlyList<Transaction>> TopExpensesAsync(
        Guid userId, string currency, DateOnly from, DateOnly to, LedgerPlaces places, int limit, CancellationToken ct = default)
        => await Counted(userId, currency, from, to, places)
            .Where(t => t.Kind == TransactionKind.Expense)
            .OrderByDescending(t => t.Amount)
            .ThenByDescending(t => t.OccurredOn)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AccountMonthSum>> AccountMonthSumsAsync(
        Guid userId, string currency, DateOnly to, CancellationToken ct = default)
    {
        var code = CurrencyCode.Create(currency);
        var rows = await Queryable()
            .Where(t => t.UserId == userId && t.AccountId != null && t.Status == TransactionStatus.Posted
                && t.Currency == code && t.OccurredOn <= to)
            .GroupBy(t => new { AccountId = t.AccountId!.Value, t.OccurredOn.Year, t.OccurredOn.Month, t.Kind })
            .Select(g => new { g.Key.AccountId, g.Key.Year, g.Key.Month, g.Key.Kind, Amount = g.Sum(t => t.Amount) })
            .ToListAsync(ct);

        return rows.Select(r => new AccountMonthSum(r.AccountId, new DateOnly(r.Year, r.Month, 1), r.Kind.Value, r.Amount)).ToList();
    }

    public async Task<IReadOnlyList<Transaction>> AccountEntriesAsync(
        Guid userId, string currency, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var code = CurrencyCode.Create(currency);
        return await Queryable()
            .Where(t => t.UserId == userId && t.AccountId != null && t.Currency == code && t.OccurredOn <= to
                && ((t.Status == TransactionStatus.Posted && t.OccurredOn >= from) || t.Status == TransactionStatus.Pending))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RecurringSum>> RecurringSumsAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var rows = await Queryable()
            .Where(t => t.UserId == userId && t.RecurringTransactionId != null && t.Status == TransactionStatus.Posted
                && t.Kind == TransactionKind.Expense && t.OccurredOn >= from && t.OccurredOn <= to)
            .GroupBy(t => t.RecurringTransactionId!.Value)
            .Select(g => new { Id = g.Key, Amount = g.Sum(t => t.Amount) })
            .ToListAsync(ct);

        return rows.Select(r => new RecurringSum(r.Id, r.Amount)).ToList();
    }

    /// <summary>What counts as income or spending anywhere: posted income, purchases and refunds.</summary>
    private IQueryable<Transaction> Counted(Guid userId) => Queryable().Where(t =>
        t.UserId == userId
        && t.Status == TransactionStatus.Posted
        && (t.Kind == TransactionKind.Income || t.Kind == TransactionKind.Expense || t.Kind == TransactionKind.Refund));

    /// <summary>What the spending charts count: the same, in one currency and period.</summary>
    private IQueryable<Transaction> Counted(Guid userId, string currency, DateOnly from, DateOnly to, LedgerPlaces places)
    {
        var code = CurrencyCode.Create(currency);
        var query = Counted(userId).Where(t =>
            t.Currency == code && t.OccurredOn >= from && t.OccurredOn <= to);

        if (!places.IsEverywhere)
        {
            var accountIds = places.AccountIds;
            var cardIds = places.CardIds;
            query = query.Where(t =>
                (t.AccountId != null && accountIds.Contains(t.AccountId.Value))
                || (t.CardId != null && cardIds.Contains(t.CardId.Value)));
        }

        return query;
    }
}
