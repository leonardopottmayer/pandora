using System.Security.Cryptography;
using System.Text;

namespace Pottmayer.Pandora.Modules.Files.Application.Library;

/// <summary>Opaque upload-link tokens and the hash kept in fil013 (the plaintext only goes to the agent).</summary>
internal static class UploadLinkTokens
{
    public static string Generate() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>SHA-256 of the token, hex-encoded (64 chars).</summary>
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
