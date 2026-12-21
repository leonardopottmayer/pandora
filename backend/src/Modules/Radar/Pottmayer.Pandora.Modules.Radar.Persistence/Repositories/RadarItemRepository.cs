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
        if (f.ReleasesOnly)
            rows = rows.Where(r => r.Tags.Contains("release")
                || DbContext.Set<Item>().Any(i => i.Id == r.ItemId && i.Plugin == "github-releases"));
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

    public async Task<IReadOnlyList<FeedRow>> ListNowQueueAsync(DateTimeOffset since, bool aiOn, int take, CancellationToken ct = default) =>
        await Rows(Ready(aiOn).Where(r => r.NotifiedAt == null && r.CreatedAt >= since
                && (DbContext.Set<Source>().Any(s => s.Id == r.SourceId && s.Delivery == SourceDelivery.Now)
                    || DbContext.Set<Topic>().Any(t => t.Id == r.TopicId && t.Delivery == SourceDelivery.Now))))
            .OrderBy(x => x.R.CreatedAt).Take(take).ToFeedRowsAsync(ct); // tracked: the job marks them

    public async Task<IReadOnlyList<FeedRow>> ListDigestAsync(Guid radarId, DateTimeOffset since, bool aiOn, int take, CancellationToken ct = default) =>
        await Rows(Ready(aiOn).Where(r => r.RadarId == radarId && r.DigestedAt == null && r.CreatedAt >= since
                && ((r.SourceId == null && r.TopicId == null)
                    || DbContext.Set<Source>().Any(s => s.Id == r.SourceId && s.Delivery == SourceDelivery.Digest)
                    || DbContext.Set<Topic>().Any(t => t.Id == r.TopicId && t.Delivery == SourceDelivery.Digest))))
            .OrderByDescending(x => x.R.MustHave)
            .ThenByDescending(x => (x.R.Relevance ?? 0) + (x.R.Quality ?? 0))
            .ThenByDescending(x => x.R.CreatedAt)
            .Take(take).ToFeedRowsAsync(ct); // tracked: the deliver job marks them

    public async Task<IReadOnlyList<FeedRow>> ListDiscoveryAsync(Guid radarId, DateTimeOffset since, int margin, int take, CancellationToken ct = default) =>
        await Rows(from r in Queryable()
                   join radar in DbContext.Set<UserRadar>() on r.RadarId equals radar.Id
                   where r.RadarId == radarId && r.DigestedAt == null && r.CreatedAt >= since && !r.MustHave
                       && r.Status == RadarItemStatus.Scored && r.Relevance < radar.MinRelevance && r.Relevance >= radar.MinRelevance - margin
                       && ((r.SourceId == null && r.TopicId == null)
                           || DbContext.Set<Source>().Any(s => s.Id == r.SourceId && s.Delivery == SourceDelivery.Digest)
                           || DbContext.Set<Topic>().Any(t => t.Id == r.TopicId && t.Delivery == SourceDelivery.Digest))
                   select r)
            .OrderByDescending(x => x.R.Relevance).ThenByDescending(x => x.R.CreatedAt)
            .Take(take).ToFeedRowsAsync(ct);

    public async Task<IReadOnlyList<FeedRow>> ListReadyAsync(Guid radarId, DateTimeOffset since, int take, CancellationToken ct = default) =>
        await Rows(Ready(true).Where(r => r.RadarId == radarId && r.CreatedAt >= since))
            .OrderByDescending(x => x.R.MustHave)
            .ThenByDescending(x => (x.R.Relevance ?? 0) + (x.R.Quality ?? 0))
            .AsNoTracking().Take(take).ToFeedRowsAsync(ct);

    public Task<int> DeleteExpiredAsync(DateTimeOffset before, CancellationToken ct = default) =>
        Queryable().Where(r => r.CreatedAt < before && !r.Saved && r.Feedback == null).ExecuteDeleteAsync(ct);

    /// <summary>
    /// Items ready to be delivered: never the filtered ones; a must-have always; without AI anything else; with AI the
    /// failed ones (shown unscored) and the scored ones at or above both thresholds, or whose quality step gave up.
    /// </summary>
    private IQueryable<RadarItem> Ready(bool aiOn) =>
        from r in Queryable()
        join radar in DbContext.Set<UserRadar>() on r.RadarId equals radar.Id
        where radar.ArchivedAt == null && r.Status != RadarItemStatus.Filtered
            && (r.MustHave || !aiOn || r.Status == RadarItemStatus.Failed
                || (r.Status == RadarItemStatus.Scored && r.Relevance >= radar.MinRelevance
                    && (r.Quality == null ? r.Attempts >= RadarItem.MaxAttempts : r.Quality >= radar.MinQuality)))
        select r;

    private IQueryable<Row> Rows(IQueryable<RadarItem> rows) =>
        from r in rows
        join i in DbContext.Set<Item>() on r.ItemId equals i.Id
        join s in DbContext.Set<Source>() on r.SourceId equals s.Id into sources
        from s in sources.DefaultIfEmpty()
        join t in DbContext.Set<Topic>() on r.TopicId equals t.Id into topics
        from t in topics.DefaultIfEmpty()
        // A topic's item shows the search that found it as its source.
        select new Row { R = r, I = i, SourceName = s != null ? s.Name : t != null ? t.Query : null, SourceIconUrl = s == null ? null : s.IconUrl };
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
