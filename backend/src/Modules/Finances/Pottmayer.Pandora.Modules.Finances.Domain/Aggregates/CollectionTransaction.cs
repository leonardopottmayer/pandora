using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

/// <summary>
/// One transaction inside one <see cref="Collection"/> (fin031). The pair is unique. Links are
/// immutable: created and removed, never edited.
/// </summary>
public sealed class CollectionTransaction : AggregateRoot<Guid>, IAuditable
{
    public Guid CollectionId { get; private set; }
    public Guid TransactionId { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private CollectionTransaction() { }

    /// <summary>Puts a transaction in a collection. That both belong to the user is enforced by the caller.</summary>
    public static CollectionTransaction Create(Guid collectionId, Guid transactionId, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            CollectionId = collectionId,
            TransactionId = transactionId,
            CreatedAt = timeProvider.GetUtcNow()
        };
}
