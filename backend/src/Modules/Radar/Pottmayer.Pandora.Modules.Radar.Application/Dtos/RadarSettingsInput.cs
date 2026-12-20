using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Dtos;

/// <summary>A radar's settings as the API and the MCP tools send them; what is left out takes the new radar's default.</summary>
public sealed record RadarSettingsInput(
    string Name, string? Icon = null, string? Color = null, string? InterestProfile = null, IReadOnlyList<string>? MustHave = null,
    IReadOnlyList<string>? Blocked = null, int? MinRelevance = null, int? MinQuality = null, bool? GroupStories = null, bool? Briefing = null,
    string? DigestFrequency = null, TimeOnly? DigestTime = null, short? DigestWeekday = null, int? DigestMaxItems = null, int? DiscoveryShare = null)
{
    public RadarSettings ToSettings()
    {
        var d = RadarSettings.Default(Name);
        return new RadarSettings(
            Name, Icon, Color, InterestProfile, MustHave, Blocked, MinRelevance ?? d.MinRelevance, MinQuality ?? d.MinQuality,
            GroupStories ?? d.GroupStories, Briefing ?? d.Briefing, DigestFrequency ?? d.DigestFrequency, DigestTime ?? d.DigestTime,
            DigestWeekday ?? d.DigestWeekday, DigestMaxItems ?? d.DigestMaxItems, DiscoveryShare ?? d.DiscoveryShare);
    }
}
