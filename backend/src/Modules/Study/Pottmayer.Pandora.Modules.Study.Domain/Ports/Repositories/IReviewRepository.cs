using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface IReviewRepository : IStandardRepository<Review, Guid>
{
    /// <summary>The card's answers that were not undone, oldest first.</summary>
    Task<IReadOnlyList<Review>> ListLiveForCardAsync(Guid cardId, CancellationToken ct = default);

    /// <summary>The live answers of many cards, oldest first.</summary>
    Task<IReadOnlyList<Review>> ListLiveForCardsAsync(IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default);

    /// <summary>The user's live answers since a moment, oldest first.</summary>
    Task<IReadOnlyList<Review>> ListLiveForUserSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct = default);

    Task<Review?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);
}
