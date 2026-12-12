using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class PackGrantRepository(IDataContextAccessor accessor)
    : StandardRepository<PackGrant, Guid>(accessor), IPackGrantRepository
{
    public Task<PackGrant?> FindAsync(Guid packId, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(g => g.PackId == packId && g.UserId == userId, ct);

    public async Task<IReadOnlyList<PackGrant>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(g => g.UserId == userId).ToListAsync(ct);
}
