namespace Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

/// <summary>The cheap filter of a source or topic (§4.1), stored as <c>filters</c>. Durations in seconds.</summary>
/// <param name="Languages">Two-letter codes; an item whose language is unknown passes.</param>
public sealed record SourceFilters(
    bool NoShorts = false, bool NoLives = false, int? MinDurationSeconds = null, int? MaxDurationSeconds = null,
    IReadOnlyList<string>? Languages = null)
{
    public static readonly SourceFilters None = new();

    public bool IsValid =>
        MinDurationSeconds is null or >= 0 && MaxDurationSeconds is null or > 0
        && (MinDurationSeconds is null || MaxDurationSeconds is null || MinDurationSeconds < MaxDurationSeconds)
        && (Languages ?? []).All(l => l.Length is >= 2 and <= 5);
}
