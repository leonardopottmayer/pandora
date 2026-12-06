using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

/// <summary>Every user's keys for other modules (Admin). No entity and no secret crosses this boundary.</summary>
public sealed class ApiKeyDirectory(IUnitOfWorkFactory factory, TimeProvider timeProvider) : IApiKeyDirectory
{
    public async Task<IReadOnlyList<DirectoryApiKey>> ListAsync(CancellationToken ct = default)
    {
        var keys = await factory.ExecuteAsync(IdentityModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IApiKeyRepository>().ListActiveAsync(token), cancellationToken: ct);
        return [.. keys.Select(ToDirectoryApiKey)];
    }

    public Task<DirectoryApiKey?> RevokeAsync(Guid apiKeyId, CancellationToken ct = default) =>
        factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var key = await ctx.AcquireRepository<IApiKeyRepository>().GetByIdAsync(apiKeyId, token);
            if (key is null || key.RevokedAt is not null) return null;

            var before = ToDirectoryApiKey(key);
            await ApiKeyRevocation.RevokeAsync(ctx, key, timeProvider.GetUtcNow(), token);
            return before;
        }, cancellationToken: ct);

    public Task<IReadOnlyList<DirectoryApiKeyRequest>?> ListRequestsAsync(
        Guid apiKeyId, string? status, DateTimeOffset? before, int limit, CancellationToken ct = default) =>
        factory.ExecuteAsync<IReadOnlyList<DirectoryApiKeyRequest>?>(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<IApiKeyRepository>().GetByIdAsync(apiKeyId, token) is null) return null;

            var (minStatus, exact) = ApiKeyRevocation.RequestFilter(status);
            var rows = await ctx.AcquireRepository<IApiKeyRequestRepository>()
                .ListByKeyAsync(apiKeyId, before, minStatus, exact, limit, token);
            return [.. rows.Select(r => new DirectoryApiKeyRequest(r.Method, r.Operation, r.Status, r.DurationMs, r.Ip, r.UserAgent, r.OccurredAt))];
        }, cancellationToken: ct);

    private static DirectoryApiKey ToDirectoryApiKey(ApiKey k) =>
        new(k.Id, k.UserId, k.Name, k.Kind, k.KeyHint, k.Access, k.Permissions, k.ExpiresAt, k.LastUsedAt, k.CreatedAt);
}
