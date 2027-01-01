using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Finances.Application.Services;

/// <summary>
/// Adds and removes the links between a collection and its transactions, with the audit event, inside the
/// caller's unit of work. The caller has already checked that both sides belong to the user.
/// </summary>
internal static class CollectionLinks
{
    /// <summary>The ids must not be in the collection yet.</summary>
    public static async Task AddAsync(
        IDataContext ctx, Guid userId, Guid collectionId, IReadOnlyCollection<Guid> transactionIds,
        TimeProvider timeProvider, CancellationToken ct)
    {
        if (transactionIds.Count == 0)
            return;

        var links = ctx.AcquireRepository<ICollectionTransactionRepository>();
        foreach (var transactionId in transactionIds)
            await links.AddAsync(CollectionTransaction.Create(collectionId, transactionId, timeProvider), ct);

        await ctx.RecordAsync(
            userId, userId, CollectionEvents.EntityType, collectionId, CollectionEvents.TransactionsAdded,
            timeProvider.GetUtcNow(), new { transactionIds }, ct: ct);
    }

    public static async Task RemoveAsync(
        IDataContext ctx, Guid userId, Guid collectionId, IReadOnlyCollection<CollectionTransaction> existing,
        TimeProvider timeProvider, CancellationToken ct)
    {
        if (existing.Count == 0)
            return;

        var links = ctx.AcquireRepository<ICollectionTransactionRepository>();
        foreach (var link in existing)
            await links.RemoveAsync(link, ct);

        await ctx.RecordAsync(
            userId, userId, CollectionEvents.EntityType, collectionId, CollectionEvents.TransactionsRemoved,
            timeProvider.GetUtcNow(), new { transactionIds = existing.Select(l => l.TransactionId).ToList() }, ct: ct);
    }
}
