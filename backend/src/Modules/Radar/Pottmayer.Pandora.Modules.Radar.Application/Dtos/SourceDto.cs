using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

public sealed record SourceDto(
    Guid Id, Guid RadarId, string Plugin, string Name, string? IconUrl, IReadOnlyDictionary<string, string> Config, SourceFilters Filters,
    string Delivery, int IntervalMinutes, string Status, DateTimeOffset? LastFetchedAt, string? LastError, int FailureCount,
    DateTimeOffset CreatedAt)
{
    public static SourceDto From(Source s) => new(
        s.Id, s.RadarId, s.Plugin, s.Name, s.IconUrl, s.Config, s.Filters, s.Delivery, s.IntervalMinutes, s.Status, s.LastFetchedAt,
        s.LastError, s.FailureCount, s.CreatedAt);
}
