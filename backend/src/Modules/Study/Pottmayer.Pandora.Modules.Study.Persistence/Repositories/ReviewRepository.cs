using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Study.Persistence.Repositories;

public sealed class ReviewRepository(IDataContextAccessor accessor)
    : StandardRepository<Review, Guid>(accessor), IReviewRepository
{
    public async Task<IReadOnlyList<Review>> ListLiveForCardAsync(Guid cardId, CancellationToken ct = default) =>
        await Queryable().Where(r => r.CardId == cardId && r.UndoneAt == null).OrderBy(r => r.ReviewedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Review>> ListLiveForCardsAsync(IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default) =>
        await Queryable().Where(r => cardIds.Contains(r.CardId) && r.UndoneAt == null).OrderBy(r => r.ReviewedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<Review>> ListLiveForUserSinceAsync(Guid userId, DateTimeOffset since, CancellationToken ct = default) =>
        await Queryable().Where(r => r.UserId == userId && r.UndoneAt == null && r.ReviewedAt >= since).OrderBy(r => r.ReviewedAt).ToListAsync(ct);

    public Task<Review?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);
}
