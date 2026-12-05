using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

/// <summary>What creating and editing a key both check: a key never holds more than its owner does today.</summary>
public sealed class ApiKeyRules(IPermissionChecker permissions)
{
    public async Task<Error?> CheckAsync(
        Guid userId, string? name, string? access, IReadOnlyList<string>? listed, DateTimeOffset? expiresAt,
        DateTimeOffset now, CancellationToken ct)
    {
        if (!ApiKey.IsValidName(name)) return IdentityErrors.InvalidApiKeyName;
        if (!ApiKeyAccess.IsSupported(access)) return IdentityErrors.InvalidApiKeyAccess;
        if (expiresAt is { } expiry && expiry <= now) return IdentityErrors.ApiKeyExpiryInPast;
        if (access == ApiKeyAccess.Full) return null;

        if (listed is not { Count: > 0 }) return IdentityErrors.ApiKeyWithoutPermissions;
        // Keys are managed with the session only, so this is the owner's own set, not a key's.
        var held = await permissions.GetEffectiveAsync(userId.ToString(), ct);
        return listed.All(held.Contains) ? null : IdentityErrors.ApiKeyPermissionNotHeld;
    }
}
