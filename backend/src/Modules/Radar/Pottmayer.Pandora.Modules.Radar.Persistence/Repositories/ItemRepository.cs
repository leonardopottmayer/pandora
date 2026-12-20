using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class ItemRepository(IDataContextAccessor accessor) : StandardRepository<Item, Guid>(accessor), IItemRepository
{
    public async Task<IReadOnlyList<Item>> ListByHashesAsync(Guid userId, IReadOnlyCollection<string> urlHashes, CancellationToken ct = default) =>
        await Queryable().Where(i => i.UserId == userId && urlHashes.Contains(i.UrlHash)).ToListAsync(ct);
}
