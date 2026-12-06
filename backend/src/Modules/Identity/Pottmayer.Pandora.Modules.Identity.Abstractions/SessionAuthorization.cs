namespace Pottmayer.Pandora.Modules.Identity.Abstractions;

/// <summary>
/// A plain <c>[Authorize]</c> accepts a session or an API key. What must stay with the session (account
/// security, managing keys) names the session scheme, so a key gets 401 there:
/// <code>[Authorize(AuthenticationSchemes = SessionAuthorization.Scheme)]</code>
/// </summary>
public static class SessionAuthorization
{
    /// <summary>Tars' JWT bearer scheme (<c>IdentityJwtBearerExtensions.DefaultJwtScheme</c>).</summary>
    public const string Scheme = "Bearer";
}
