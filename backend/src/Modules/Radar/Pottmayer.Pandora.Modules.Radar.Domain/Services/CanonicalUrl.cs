using System.Security.Cryptography;
using System.Text;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Services;

/// <summary>
/// §3.3: the URL an item is deduplicated by. Tracking parameters and the fragment go, the host is lower case,
/// and a trailing slash is dropped, so the same post from two feeds is one item.
/// </summary>
public static class CanonicalUrl
{
    private static readonly string[] TrackingPrefixes = ["utm_", "mc_", "pk_"];

    private static readonly HashSet<string> TrackingNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "fbclid", "gclid", "dclid", "msclkid", "igshid", "ref", "ref_src", "source", "si", "feature", "sk", "gi", "oc",
    };

    public static string Normalize(string url)
    {
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return url.Trim();

        var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !IsTracking(p.Split('=')[0]))
            .ToList();
        var path = uri.AbsolutePath.Length > 1 ? uri.AbsolutePath.TrimEnd('/') : uri.AbsolutePath;
        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www.", StringComparison.Ordinal)) host = host[4..];
        // youtu.be/ID and m.youtube.com are the same video as youtube.com/watch?v=ID.
        if (host == "youtu.be") return $"https://youtube.com/watch?v={path.TrimStart('/')}";
        if (host == "m.youtube.com") host = "youtube.com";

        var port = uri.IsDefaultPort ? string.Empty : $":{uri.Port}";
        return $"{uri.Scheme}://{host}{port}{path}{(query.Count > 0 ? "?" + string.Join('&', query) : string.Empty)}";
    }

    /// <summary>The hex SHA-256 of the normalized URL (rdr004.url_hash).</summary>
    public static string Hash(string normalizedUrl) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedUrl)));

    private static bool IsTracking(string name) =>
        TrackingNames.Contains(name) || TrackingPrefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
}
