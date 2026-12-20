using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

public sealed record TopicDto(
    Guid Id, Guid RadarId, string Query, string? Language, IReadOnlyList<string> Plugins, SourceFilters Filters, string Delivery,
    int IntervalMinutes, string Status, DateTimeOffset? LastFetchedAt, string? LastError, int FailureCount, DateTimeOffset CreatedAt)
{
    public static TopicDto From(Topic t) => new(
        t.Id, t.RadarId, t.Query, t.Language, t.Plugins, t.Filters, t.Delivery, t.IntervalMinutes, t.Status, t.LastFetchedAt, t.LastError,
        t.FailureCount, t.CreatedAt);
}
