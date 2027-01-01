using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class CollectionRepository(IDataContextAccessor accessor)
    : StandardRepository<Collection, Guid>(accessor), ICollectionRepository
{
    public Task<Collection?> FindByIdForUserAsync(Guid id, Guid userId, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, ct);

    public async Task<IReadOnlyList<Collection>> GetAllForUserAsync(Guid userId, CancellationToken ct = default)
        => await Queryable()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);

    public Task<int> CountByIdsForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default)
        => Queryable().CountAsync(c => c.UserId == userId && ids.Contains(c.Id), ct);

    public Task<bool> ExistsWithNameAsync(Guid userId, string name, Guid? excludingId, CancellationToken ct = default)
    {
        var normalized = name.Trim().ToLower();
        var query = Queryable().Where(c => c.UserId == userId && c.Name.ToLower() == normalized);

        if (excludingId is not null)
            query = query.Where(c => c.Id != excludingId);

        return query.AnyAsync(ct);
    }
}
