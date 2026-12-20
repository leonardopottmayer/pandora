namespace Pottmayer.Pandora.Modules.Radar.Abstractions;

/// <summary>The Channels categories Radar raises; the user picks the channels of each.</summary>
public static class RadarCategories
{
    /// <summary>An item from a source delivered right away.</summary>
    public const string Now = "radar.now";

    /// <summary>A radar's digest.</summary>
    public const string Digest = "radar.digest";

    /// <summary>A radar's daily briefing (R4).</summary>
    public const string Briefing = "radar.briefing";
}
