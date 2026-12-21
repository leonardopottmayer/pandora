using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface IRadarItemRepository : IStandardRepository<RadarItem, Guid>
{
    Task<RadarItem?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Which of these items the radar already has.</summary>
    Task<IReadOnlySet<Guid>> ItemIdsInRadarAsync(Guid radarId, IReadOnlyCollection<Guid> itemIds, CancellationToken ct = default);

    /// <summary>The feed: newest first, with the item and its source's name.</summary>
    Task<IReadOnlyList<FeedRow>> ListFeedAsync(Guid userId, FeedFilter filter, CancellationToken ct = default);

    /// <summary>New items created since <paramref name="since"/> in radars not archived, oldest first; sources delivered <c>now</c> go first.</summary>
    Task<IReadOnlyList<FeedRow>> ListRelevanceQueueAsync(DateTimeOffset since, int take, CancellationToken ct = default);

    /// <summary>Scored items at or above their radar's minimum relevance that have no quality yet, best first.</summary>
    Task<IReadOnlyList<FeedRow>> ListQualityQueueAsync(DateTimeOffset since, int take, CancellationToken ct = default);

    /// <summary>The titles of the radar's latest items with this feedback, for the relevance prompt.</summary>
    Task<IReadOnlyList<string>> FeedbackTitlesAsync(Guid radarId, string feedback, int take, CancellationToken ct = default);

    /// <summary>How many of the user's items had the relevance (or the quality) step since then.</summary>
    Task<int> CountScoredSinceAsync(Guid userId, DateTimeOffset since, bool quality, CancellationToken ct = default);

    /// <summary>Items of sources delivered <c>now</c>, created since then, not notified yet and ready to go (§5.1).</summary>
    Task<IReadOnlyList<FeedRow>> ListNowQueueAsync(DateTimeOffset since, bool aiOn, int take, CancellationToken ct = default);

    /// <summary>A radar's digest (§5.2): items of digest sources not sent yet, ready to go, must-have first, then best scores.</summary>
    Task<IReadOnlyList<FeedRow>> ListDigestAsync(Guid radarId, DateTimeOffset since, bool aiOn, int take, CancellationToken ct = default);

    /// <summary>
    /// The digest's discovery candidates (R5): scored just under the radar's relevance bar (up to
    /// <paramref name="margin"/> points), not sent yet, from digest sources or topics; tracked.
    /// </summary>
    Task<IReadOnlyList<FeedRow>> ListDiscoveryAsync(Guid radarId, DateTimeOffset since, int margin, int take, CancellationToken ct = default);

    /// <summary>A radar's ready items created since then, whatever their delivery, best first: what a briefing reads (§5.3).</summary>
    Task<IReadOnlyList<FeedRow>> ListReadyAsync(Guid radarId, DateTimeOffset since, int take, CancellationToken ct = default);

    /// <summary>Retention (§6): deletes items of a radar created before then that are neither saved nor marked.</summary>
    Task<int> DeleteExpiredAsync(DateTimeOffset before, CancellationToken ct = default);
}

/// <param name="ShowHidden">Also the items the cheap filter stopped and those under the radar's thresholds.</param>
/// <param name="ReleasesOnly">The Releases view (R5): `github-releases` items and items tagged `release`.</param>
public sealed record FeedFilter(
    Guid? RadarId, Guid? SourceId, string? Tag, bool UnreadOnly, bool SavedOnly, bool ShowHidden, int Skip, int Take, bool ReleasesOnly = false);

/// <summary>A row of the feed: the radar item, its item, and the name and icon of the source it came from.</summary>
public sealed record FeedRow(RadarItem RadarItem, Item Item, string? SourceName, string? SourceIconUrl, string? Plugin);
