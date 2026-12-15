using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;

public interface ICardRepository : IStandardRepository<Card, Guid>
{
    Task<Card?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Every status; oldest first.</summary>
    Task<IReadOnlyList<Card>> ListForTopicAsync(Guid topicId, CancellationToken ct = default);

    /// <summary>The user's active cards, optionally of one topic.</summary>
    Task<IReadOnlyList<Card>> ListActiveForUserAsync(Guid userId, Guid? topicId, CancellationToken ct = default);
}
