using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;

public interface IApiKeyRequestRepository : IStandardRepository<ApiKeyRequest, Guid>
{
    /// <summary>
    /// A key's requests older than <paramref name="before"/>, newest first. <paramref name="minStatus"/>
    /// keeps only answers from that status up (400: errors); <paramref name="status"/> only that one (403: denied).
    /// </summary>
    Task<IReadOnlyList<ApiKeyRequest>> ListByKeyAsync(
        Guid apiKeyId, DateTimeOffset? before, int? minStatus, int? status, int limit, CancellationToken ct = default);
}
