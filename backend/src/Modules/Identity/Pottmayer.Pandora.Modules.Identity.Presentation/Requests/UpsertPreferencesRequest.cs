namespace Pottmayer.Pandora.Modules.Identity.Presentation.Requests;

public sealed record UpsertPreferencesRequest(
    string Theme,
    string Language,
    string TimeZone,
    string WeekStartsOn,
    string Palette,
    string? AccentColor,
    IReadOnlyList<string>? MobileShortcuts = null);
