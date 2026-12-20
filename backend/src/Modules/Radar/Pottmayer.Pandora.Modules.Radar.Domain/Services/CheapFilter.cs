using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Services;

/// <summary>
/// §4.1: the filter before any AI. Returns why an item stops (<c>short</c>, <c>live</c>, <c>too-short</c>,
/// <c>too-long</c>, <c>language</c>, <c>blocked:word</c>), or null when it goes on.
/// </summary>
public static class CheapFilter
{
    public static string? Reason(ItemExtra extra, string text, SourceFilters filters, IEnumerable<string> blocked)
    {
        if (filters.NoShorts && extra.IsShort) return "short";
        if (filters.NoLives && extra.IsLive) return "live";
        if (extra.DurationSeconds is { } duration)
        {
            if (filters.MinDurationSeconds is { } min && duration < min) return "too-short";
            if (filters.MaxDurationSeconds is { } max && duration > max) return "too-long";
        }
        if (filters.Languages is { Count: > 0 } languages && extra.Language is { } language
            && !languages.Any(l => language.StartsWith(l, StringComparison.OrdinalIgnoreCase)))
            return "language";
        return UserRadar.FindWord(blocked, text) is { } word ? $"blocked:{word}" : null;
    }
}
