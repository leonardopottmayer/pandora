namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>Everything about a radar the user edits (rdr001).</summary>
/// <param name="DigestWeekday">0 = Sunday … 6 = Saturday; a weekly digest only.</param>
/// <param name="DiscoveryShare">Percent of the digest kept for a discovery (R5), 0 to 50.</param>
public sealed record RadarSettings(
    string Name, string? Icon, string? Color, string? InterestProfile, IReadOnlyList<string>? MustHave, IReadOnlyList<string>? Blocked,
    int MinRelevance, int MinQuality, bool GroupStories, bool Briefing, string DigestFrequency, TimeOnly DigestTime, short DigestWeekday,
    int DigestMaxItems, int DiscoveryShare)
{
    /// <summary>A new radar's settings: a daily digest at 8:00, thresholds at 60.</summary>
    public static RadarSettings Default(string name) =>
        new(name, null, null, null, null, null, 60, 60, false, false, Values.DigestFrequency.Daily, new TimeOnly(8, 0), 1, 10, 0);
}
