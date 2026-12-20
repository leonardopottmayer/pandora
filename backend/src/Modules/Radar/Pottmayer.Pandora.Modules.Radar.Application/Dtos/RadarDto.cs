using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

public sealed record RadarDto(
    Guid Id, string Name, string? Icon, string? Color, int Position, string? InterestProfile, IReadOnlyList<string> MustHave,
    IReadOnlyList<string> Blocked, int MinRelevance, int MinQuality, bool GroupStories, bool Briefing, string DigestFrequency,
    TimeOnly DigestTime, short DigestWeekday, int DigestMaxItems, int DiscoveryShare, DateTimeOffset CreatedAt)
{
    public static RadarDto From(UserRadar r) => new(
        r.Id, r.Name, r.Icon, r.Color, r.Position, r.InterestProfile, r.MustHave, r.Blocked, r.MinRelevance, r.MinQuality, r.GroupStories,
        r.Briefing, r.DigestFrequency, r.DigestTime, r.DigestWeekday, r.DigestMaxItems, r.DiscoveryShare, r.CreatedAt);
}
