namespace Pottmayer.Pandora.Modules.Radar.Domain.Values;

/// <summary>The user's thumbs on an item.</summary>
public static class ItemFeedback
{
    public const string Up = "up";
    public const string Down = "down";

    public static readonly IReadOnlyList<string> All = [Up, Down];

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}
