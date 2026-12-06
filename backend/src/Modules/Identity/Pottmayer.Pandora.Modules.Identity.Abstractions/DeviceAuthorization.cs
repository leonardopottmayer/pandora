namespace Pottmayer.Pandora.Modules.Identity.Abstractions;

/// <summary>
/// How an endpoint asks for a paired device's key (see docs/architecture/en/desktop-client.md §4.5):
/// <code>[Authorize(AuthenticationSchemes = DeviceAuthorization.Scheme, Policy = DeviceAuthorization.Policy)]</code>
/// What the device may do there is decided by its key's permissions, like any API key.
/// </summary>
public static class DeviceAuthorization
{
    /// <summary>The authentication scheme reading the <c>X-Api-Key</c> header.</summary>
    public const string Scheme = "ApiKey";

    /// <summary>Any paired, non-revoked device.</summary>
    public const string Policy = "device";

    public const string DeviceIdClaim = "device_id";
}
