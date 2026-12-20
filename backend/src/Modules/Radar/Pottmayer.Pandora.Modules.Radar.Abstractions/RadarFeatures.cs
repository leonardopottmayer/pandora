namespace Pottmayer.Pandora.Modules.Radar.Abstractions;

/// <summary>
/// Feature flag keys of the Radar module. The module declares them in its <c>ApplicationDI</c>.
/// </summary>
public static class RadarFeatures
{
    /// <summary>Gates the whole module.</summary>
    public const string Radar = RadarModule.Name;

    /// <summary>Relevance and quality scores, stories and the briefing. Off: items skip both scores.</summary>
    public const string Ai = Radar + ".ai";

    /// <summary>Digests and briefings.</summary>
    public const string Digest = Radar + ".digest";
}
