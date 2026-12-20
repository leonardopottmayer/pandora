using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Values;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Persistence.Repositories;

public sealed class RadarItemRepository(IDataContextAccessor accessor) : StandardRepository<RadarItem, Guid>(accessor), IRadarItemRepository
{
    public Task<RadarItem?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId, ct);

    public async Task<IReadOnlySet<Guid>> ItemIdsInRadarAsync(Guid radarId, IReadOnlyCollection<Guid> itemIds, CancellationToken ct = default) =>
        (await Queryable().Where(r => r.RadarId == radarId && itemIds.Contains(r.ItemId)).Select(r => r.ItemId).ToListAsync(ct)).ToHashSet();

    public async Task<IReadOnlyList<FeedRow>> ListFeedAsync(Guid userId, FeedFilter f, CancellationToken ct = default)
    {
        var rows = Queryable().Where(r => r.UserId == userId);
        if (f.RadarId is { } radarId) rows = rows.Where(r => r.RadarId == radarId);
        if (f.SourceId is { } sourceId) rows = rows.Where(r => r.SourceId == sourceId);
        if (f.Tag is { Length: > 0 } tag) rows = rows.Where(r => r.Tags.Contains(tag));
        if (f.UnreadOnly) rows = rows.Where(r => r.ReadAt == null);
        if (f.SavedOnly) rows = rows.Where(r => r.Saved);
        if (!f.ShowHidden) rows = rows.Where(r => r.Status != RadarItemStatus.Filtered);

        var query =
            from r in rows
            join i in DbContext.Set<Item>() on r.ItemId equals i.Id
            join s in DbContext.Set<Source>() on r.SourceId equals s.Id into sources
            from s in sources.DefaultIfEmpty()
            orderby r.CreatedAt descending, r.Id descending
            select new FeedRow(r, i, s == null ? null : s.Name, s == null ? null : s.IconUrl, i.Plugin);

        return await query.AsNoTracking().Skip(f.Skip).Take(f.Take).ToListAsync(ct);
    }
}
