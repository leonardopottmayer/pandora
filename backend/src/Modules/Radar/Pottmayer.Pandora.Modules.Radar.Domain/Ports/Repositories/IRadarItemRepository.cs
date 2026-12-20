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
}

/// <param name="ShowHidden">Also the items the cheap filter stopped and those under the radar's thresholds.</param>
public sealed record FeedFilter(
    Guid? RadarId, Guid? SourceId, string? Tag, bool UnreadOnly, bool SavedOnly, bool ShowHidden, int Skip, int Take);

/// <summary>A row of the feed: the radar item, its item, and the name and icon of the source it came from.</summary>
public sealed record FeedRow(RadarItem RadarItem, Item Item, string? SourceName, string? SourceIconUrl, string? Plugin);
