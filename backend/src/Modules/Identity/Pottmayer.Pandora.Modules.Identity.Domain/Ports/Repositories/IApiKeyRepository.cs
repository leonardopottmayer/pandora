using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;

public interface IApiKeyRepository : IStandardRepository<ApiKey, Guid>
{
    /// <summary>The non-revoked key with this hash, if any; expiry is the caller's check.</summary>
    Task<ApiKey?> FindActiveByKeyHashAsync(string keyHash, CancellationToken ct = default);

    /// <summary>The user's non-revoked key, or null when it does not exist, is revoked or is someone else's.</summary>
    Task<ApiKey?> FindActiveForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Every user's non-revoked keys, newest first.</summary>
    Task<IReadOnlyList<ApiKey>> ListActiveAsync(CancellationToken ct = default);

    /// <summary>The user's non-revoked keys, newest first.</summary>
    Task<IReadOnlyList<ApiKey>> ListActiveByUserAsync(Guid userId, CancellationToken ct = default);
}
