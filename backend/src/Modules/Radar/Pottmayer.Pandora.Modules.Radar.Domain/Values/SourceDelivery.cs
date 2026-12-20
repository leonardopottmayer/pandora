namespace Pottmayer.Pandora.Modules.Radar.Domain.Values;

/// <summary>How a source's or topic's items reach the user: right away, in the radar's digest, or only in the feed.</summary>
public static class SourceDelivery
{
    public const string Now = "now";
    public const string Digest = "digest";
    public const string Feed = "feed";

    public static readonly IReadOnlyList<string> All = [Now, Digest, Feed];

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}
