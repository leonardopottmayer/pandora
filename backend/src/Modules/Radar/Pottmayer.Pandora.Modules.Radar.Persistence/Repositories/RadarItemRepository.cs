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
        if (!f.ShowHidden)
        {
            // Filtered, or scored under the radar's thresholds; a must-have item always shows.
            rows = from r in rows
                   join radar in DbContext.Set<UserRadar>() on r.RadarId equals radar.Id
                   where r.Status != RadarItemStatus.Filtered
                       && (r.MustHave || ((r.Relevance == null || r.Relevance >= radar.MinRelevance) && (r.Quality == null || r.Quality >= radar.MinQuality)))
                   select r;
        }
        return await Rows(rows).OrderByDescending(x => x.R.CreatedAt).ThenByDescending(x => x.R.Id)
            .AsNoTracking().Skip(f.Skip).Take(f.Take).ToFeedRowsAsync(ct);
    }

    public async Task<IReadOnlyList<FeedRow>> ListRelevanceQueueAsync(DateTimeOffset since, int take, CancellationToken ct = default)
    {
        var rows = from r in Queryable()
                   join radar in DbContext.Set<UserRadar>() on r.RadarId equals radar.Id
                   where r.Status == RadarItemStatus.New && r.CreatedAt >= since && radar.ArchivedAt == null
                   select r;
        return await Rows(rows)
            .OrderBy(x => DbContext.Set<Source>().Any(s => s.Id == x.R.SourceId && s.Delivery == SourceDelivery.Now) ? 0 : 1)
            .ThenBy(x => x.R.CreatedAt)
            .AsNoTracking().Take(take).ToFeedRowsAsync(ct);
    }

    public async Task<IReadOnlyList<FeedRow>> ListQualityQueueAsync(DateTimeOffset since, int take, CancellationToken ct = default)
    {
        var rows = from r in Queryable()
                   join radar in DbContext.Set<UserRadar>() on r.RadarId equals radar.Id
                   where r.Status == RadarItemStatus.Scored && r.QualityAt == null && r.Attempts < RadarItem.MaxAttempts
                       && r.CreatedAt >= since && radar.ArchivedAt == null && r.Relevance >= radar.MinRelevance
                   select r;
        return await Rows(rows).OrderByDescending(x => x.R.Relevance).ThenBy(x => x.R.CreatedAt)
            .AsNoTracking().Take(take).ToFeedRowsAsync(ct);
    }

    public async Task<IReadOnlyList<string>> FeedbackTitlesAsync(Guid radarId, string feedback, int take, CancellationToken ct = default) =>
        await (from r in Queryable()
               join i in DbContext.Set<Item>() on r.ItemId equals i.Id
               where r.RadarId == radarId && r.Feedback == feedback
               orderby r.UpdatedAt descending
               select i.Title).Take(take).ToListAsync(ct);

    public Task<int> CountScoredSinceAsync(Guid userId, DateTimeOffset since, bool quality, CancellationToken ct = default) =>
        quality
            ? Queryable().CountAsync(r => r.UserId == userId && r.QualityAt >= since, ct)
            : Queryable().CountAsync(r => r.UserId == userId && r.ScoredAt >= since, ct);

    private IQueryable<Row> Rows(IQueryable<RadarItem> rows) =>
        from r in rows
        join i in DbContext.Set<Item>() on r.ItemId equals i.Id
        join s in DbContext.Set<Source>() on r.SourceId equals s.Id into sources
        from s in sources.DefaultIfEmpty()
        select new Row { R = r, I = i, SourceName = s == null ? null : s.Name, SourceIconUrl = s == null ? null : s.IconUrl };
}

/// <summary>A feed row while still a query: EF orders on member-initialised types, not on records built by constructor.</summary>
internal sealed class Row
{
    public required RadarItem R { get; init; }
    public required Item I { get; init; }
    public string? SourceName { get; init; }
    public string? SourceIconUrl { get; init; }
}

internal static class RowQueries
{
    public static async Task<IReadOnlyList<FeedRow>> ToFeedRowsAsync(this IQueryable<Row> rows, CancellationToken ct) =>
        [.. (await rows.ToListAsync(ct)).Select(x => new FeedRow(x.R, x.I, x.SourceName, x.SourceIconUrl, x.I.Plugin))];
}
