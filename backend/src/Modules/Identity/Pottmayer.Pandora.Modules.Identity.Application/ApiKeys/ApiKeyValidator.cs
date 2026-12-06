using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Identity.Abstractions.Contracts;
using Pottmayer.Tars.Security.Identity.Abstractions.Results;

namespace Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

/// <summary>
/// Turns an <c>X-Api-Key</c> into the owner's principal: the user's <c>Id</c> (so the user context
/// works exactly as with a session), the key's id, access and permissions and, for a paired computer,
/// the device id. A revoked, expired or unknown key fails authentication.
/// </summary>
/// <remarks>
/// The lookup runs in a scope of its own. Authentication happens before the request has a user, and the
/// request's user context is resolved once and cached: a unit of work committed in the request scope here
/// would let the auditing interceptor cache it empty for the rest of the request.
/// </remarks>
public sealed class ApiKeyValidator(IServiceScopeFactory scopes, TimeProvider timeProvider) : IApiKeyValidator
{
    public async ValueTask<AuthenticationResult?> ValidateAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        var keyHash = ApiKeySecrets.Hash(apiKey);
        var now = timeProvider.GetUtcNow();

        await using var scope = scopes.CreateAsyncScope();
        var factory = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>();
        var found = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, ct) =>
        {
            var keys = ctx.AcquireRepository<IApiKeyRepository>();
            var key = await keys.FindActiveByKeyHashAsync(keyHash, ct);
            if (key is null || !key.IsUsableAt(now)) return null;

            if (key.Touch(now))
                await keys.UpdateAsync(key, ct);
            var device = await ctx.AcquireRepository<IDeviceRepository>().FindByApiKeyIdAsync(key.Id, ct);
            return new { Key = key, DeviceId = device?.Id };
        }, cancellationToken: cancellationToken);

        if (found is null) return null;

        var userId = found.Key.UserId.ToString();
        List<ClaimData> claims =
        [
            // The user context needs a subject claim to resolve the user, as a session token carries one.
            new("sub", userId),
            new(nameof(UserData.Id), userId),
            new(ApiKeyClaims.KeyId, found.Key.Id.ToString()),
            new(ApiKeyClaims.Access, found.Key.Access),
            .. found.Key.Permissions.Select(p => new ClaimData(ApiKeyClaims.Permission, p)),
        ];
        if (found.DeviceId is { } deviceId)
            claims.Add(new ClaimData(DeviceAuthorization.DeviceIdClaim, deviceId.ToString()));

        return new AuthenticationResult { Subject = userId, Claims = claims };
    }
}
