namespace Pottmayer.Pandora.Modules.Radar.Domain.Values;

/// <summary>Where an item stands in a radar: waiting for scores, stopped by the cheap filter, scored, or failed twice in the AI.</summary>
public static class RadarItemStatus
{
    public const string New = "new";
    public const string Filtered = "filtered";
    public const string Scored = "scored";
    public const string Failed = "failed";

    public static readonly IReadOnlyList<string> All = [New, Filtered, Scored, Failed];

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}
