namespace Pottmayer.Pandora.Modules.Career.Domain.Values;

/// <summary>The small text rules every Career form shares.</summary>
public static class Text
{
    public const int UrlMaxLength = 300;

    /// <summary>Trimmed, or null when blank.</summary>
    public static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>An absolute http(s) address, so a link rendered from it can never run script.</summary>
    public static bool IsUrl(string? value) =>
        value is null
        || value.Length <= UrlMaxLength
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
