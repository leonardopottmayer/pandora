using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.Repositories;

public sealed class ApiKeyRequestRepository(IDataContextAccessor accessor)
    : StandardRepository<ApiKeyRequest, Guid>(accessor), IApiKeyRequestRepository
{
    public async Task<IReadOnlyList<ApiKeyRequest>> ListByKeyAsync(
        Guid apiKeyId, DateTimeOffset? before, int? minStatus, int? status, int limit, CancellationToken ct = default)
    {
        var query = Queryable().Where(r => r.ApiKeyId == apiKeyId);
        if (before is { } cursor) query = query.Where(r => r.OccurredAt < cursor);
        if (minStatus is { } min) query = query.Where(r => r.Status >= min);
        if (status is { } only) query = query.Where(r => r.Status == only);

        return await query.OrderByDescending(r => r.OccurredAt).Take(limit).ToListAsync(ct);
    }
}
