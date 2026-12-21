using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

namespace Pottmayer.Pandora.Modules.Radar.Application.Services;

/// <summary>The registered plugins, found by key or guessed from what the user pasted.</summary>
public sealed class RadarPlugins(IEnumerable<IRadarPlugin> plugins)
{
    // rss accepts any URL, so it is tried last.
    public IReadOnlyList<IRadarPlugin> All { get; } = [.. plugins.OrderBy(p => p.Key == "rss").ThenBy(p => p.Key)];

    public IRadarPlugin? Find(string? key) => All.FirstOrDefault(p => p.Key == key);

    /// <summary>Whether every key names a plugin that can search (a topic's plugins).</summary>
    public bool CanSearchAll(IReadOnlyCollection<string> keys) => keys.Count > 0 && keys.All(k => Find(k) is { CanSearch: true });

    public IRadarPlugin? Guess(string input) => All.FirstOrDefault(p => p.CanFollow && p.Recognizes(input.Trim()));
}
