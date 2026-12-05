namespace Pottmayer.Pandora.Modules.Identity.Abstractions;

/// <summary>
/// Claims a request authenticated with an API key carries, besides the owner's id. Their presence is
/// how the rest of the system tells a key from a session (usage log, rate limit, permission bound).
/// </summary>
public static class ApiKeyClaims
{
    public const string KeyId = "api_key_id";

    /// <summary><c>full</c> or <c>listed</c>.</summary>
    public const string Access = "api_key_access";

    /// <summary>One claim per permission of a <c>listed</c> key.</summary>
    public const string Permission = "api_key_permission";

    public const string FullAccess = "full";
}
