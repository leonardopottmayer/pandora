using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class CollectionTransactionRepository(IDataContextAccessor accessor)
    : StandardRepository<CollectionTransaction, Guid>(accessor), ICollectionTransactionRepository
{
    public async Task<IReadOnlyList<CollectionTransaction>> GetByCollectionAsync(
        Guid collectionId, IReadOnlyCollection<Guid> transactionIds, CancellationToken ct = default)
        => await Queryable()
            .Where(l => l.CollectionId == collectionId && transactionIds.Contains(l.TransactionId))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CollectionTransaction>> GetByTransactionAsync(Guid transactionId, CancellationToken ct = default)
        => await Queryable().Where(l => l.TransactionId == transactionId).ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> GetTransactionIdsAsync(IReadOnlyCollection<Guid> collectionIds, CancellationToken ct = default)
        => await Queryable()
            .Where(l => collectionIds.Contains(l.CollectionId))
            .Select(l => l.TransactionId)
            .Distinct()
            .ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountByCollectionsAsync(
        IReadOnlyCollection<Guid> collectionIds, CancellationToken ct = default)
        => await Queryable()
            .Where(l => collectionIds.Contains(l.CollectionId))
            .GroupBy(l => l.CollectionId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, ct);
}
