using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Requests;

/// <summary>A radar's settings; what is left out takes the new radar's default.</summary>
public sealed record RadarRequest(
    string Name, string? Icon = null, string? Color = null, string? InterestProfile = null, IReadOnlyList<string>? MustHave = null,
    IReadOnlyList<string>? Blocked = null, int? MinRelevance = null, int? MinQuality = null, bool? GroupStories = null, bool? Briefing = null,
    string? DigestFrequency = null, TimeOnly? DigestTime = null, short? DigestWeekday = null, int? DigestMaxItems = null, int? DiscoveryShare = null);

/// <param name="Plugin">Null to guess it from the first value.</param>
public sealed record ResolveSourceRequest(string? Plugin, Dictionary<string, string> Values);

public sealed record FollowSourceRequest(
    Guid RadarId, string Plugin, Dictionary<string, string> Values, SourceFilters? Filters = null, string Delivery = "digest", int IntervalMinutes = 60);

public sealed record UpdateSourceRequest(
    Guid RadarId, string Name, SourceFilters Filters, string Delivery, int IntervalMinutes, bool Paused);

/// <param name="Feedback"><c>up</c>, <c>down</c> or <c>none</c> to clear; null leaves it.</param>
public sealed record MarkItemRequest(string? Feedback = null, bool? Saved = null, bool? Read = null);

public sealed record ImportYouTubeRequest(Guid AccountId, string? Delivery = null, int? IntervalMinutes = null);
