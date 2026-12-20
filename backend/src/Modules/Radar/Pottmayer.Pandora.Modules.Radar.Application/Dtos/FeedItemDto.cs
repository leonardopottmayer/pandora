using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

/// <summary>A card of the feed. <see cref="Id"/> is the item in this radar (rdr005), the id feedback and marks use.</summary>
public sealed record FeedItemDto(
    Guid Id, Guid RadarId, Guid ItemId, Guid? SourceId, string? SourceName, string? SourceIconUrl, string Plugin, string Url, string Title,
    string? Author, DateTimeOffset? PublishedAt, string? Excerpt, string? ThumbnailUrl, ItemExtra Extra, string Status, string? FilterReason,
    int? Relevance, int? Quality, string? Summary, string? Reason, string? QualityReason, IReadOnlyList<string> Tags, bool MustHave,
    bool Discovery, string? Feedback, bool Saved, DateTimeOffset? ReadAt, DateTimeOffset CreatedAt, Guid? TopicId, Guid? StoryId)
{
    public static FeedItemDto From(FeedRow row)
    {
        var (r, i) = (row.RadarItem, row.Item);
        return new(
            r.Id, r.RadarId, i.Id, r.SourceId, row.SourceName, row.SourceIconUrl, i.Plugin, i.Url, i.Title, i.Author, i.PublishedAt, i.Excerpt,
            i.ThumbnailUrl, i.Extra, r.Status, r.FilterReason, r.Relevance, r.Quality, r.Summary, r.Reason, r.QualityReason, r.Tags, r.MustHave,
            r.Discovery, r.Feedback, r.Saved, r.ReadAt, r.CreatedAt, r.TopicId, r.StoryId);
    }
}
