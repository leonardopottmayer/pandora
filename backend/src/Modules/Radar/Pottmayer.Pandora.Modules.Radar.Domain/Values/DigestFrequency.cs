namespace Pottmayer.Pandora.Modules.Radar.Domain.Values;

/// <summary>How often a radar's digest goes out.</summary>
public static class DigestFrequency
{
    public const string Daily = "daily";
    public const string Weekly = "weekly";
    public const string Off = "off";

    public static readonly IReadOnlyList<string> All = [Daily, Weekly, Off];

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}
