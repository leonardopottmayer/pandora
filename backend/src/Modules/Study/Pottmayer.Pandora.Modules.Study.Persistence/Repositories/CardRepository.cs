using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class CardRepository(IDataContextAccessor accessor)
    : StandardRepository<Card, Guid>(accessor), ICardRepository
{
    public Task<Card?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);

    public async Task<IReadOnlyList<Card>> ListForTopicAsync(Guid topicId, CancellationToken ct = default) =>
        await Queryable().Where(c => c.TopicId == topicId).OrderBy(c => c.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Card>> ListActiveForUserAsync(Guid userId, Guid? topicId, CancellationToken ct = default) =>
        await Queryable().Where(c => c.UserId == userId && c.Status == Card.Active && (topicId == null || c.TopicId == topicId))
                         .OrderBy(c => c.CreatedAt).ToListAsync(ct);
}
