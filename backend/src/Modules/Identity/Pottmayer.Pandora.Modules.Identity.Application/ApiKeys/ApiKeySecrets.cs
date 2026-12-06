using System.Security.Cryptography;
using System.Text;

namespace Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

/// <summary>
/// API key secrets: opaque, shown once, stored only as SHA-256. The <c>pdk_</c> prefix (from the first
/// device keys, kept so paired computers keep working) makes a leaked key recognizable in logs and
/// secret scanners.
/// </summary>
internal static class ApiKeySecrets
{
    private const string Prefix = "pdk_";

    public static string Generate() =>
        Prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>SHA-256 of the key, hex-encoded (64 chars). Deterministic, so it can be looked up.</summary>
    public static string Hash(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();

    /// <summary>What the screen shows to tell keys apart: <c>pdk_a1B2…x9Yz</c>.</summary>
    public static string Hint(string key) => $"{key[..8]}…{key[^4..]}";
}
