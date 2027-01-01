using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;

public interface ICollectionTransactionRepository : IStandardRepository<CollectionTransaction, Guid>
{
    /// <summary>The links of one collection to any of these transactions.</summary>
    Task<IReadOnlyList<CollectionTransaction>> GetByCollectionAsync(
        Guid collectionId, IReadOnlyCollection<Guid> transactionIds, CancellationToken ct = default);

    /// <summary>Every collection link of one transaction.</summary>
    Task<IReadOnlyList<CollectionTransaction>> GetByTransactionAsync(Guid transactionId, CancellationToken ct = default);

    /// <summary>Distinct ids of the transactions in <em>any</em> of these collections, to filter listings.</summary>
    Task<IReadOnlyList<Guid>> GetTransactionIdsAsync(IReadOnlyCollection<Guid> collectionIds, CancellationToken ct = default);

    /// <summary>How many transactions each collection holds; an empty one is left out.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByCollectionsAsync(IReadOnlyCollection<Guid> collectionIds, CancellationToken ct = default);
}
