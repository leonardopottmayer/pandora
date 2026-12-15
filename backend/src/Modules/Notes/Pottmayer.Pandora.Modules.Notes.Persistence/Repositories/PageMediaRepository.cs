using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Notes.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Notes.Persistence.Repositories;

public sealed class PageMediaRepository(IDataContextAccessor accessor)
    : StandardRepository<PageMedia, Guid>(accessor), IPageMediaRepository
{
    public async Task<IReadOnlyList<PageMedia>> GetByPageAsync(Guid pageId, CancellationToken ct = default)
        => await Queryable().Where(r => r.PageId == pageId).ToListAsync(ct);

    public async Task<IReadOnlyList<PageMedia>> GetByMediaAsync(IReadOnlyCollection<Guid> mediaIds, CancellationToken ct = default)
    {
        if (mediaIds.Count == 0)
            return [];
        return await Queryable().Where(r => mediaIds.Contains(r.MediaId)).ToListAsync(ct);
    }

    public async Task RemoveByPageAsync(Guid pageId, CancellationToken ct = default)
    {
        var rows = await Queryable().Where(r => r.PageId == pageId).ToListAsync(ct);
        if (rows.Count > 0)
            await RemoveRangeAsync(rows, ct);
    }
}
