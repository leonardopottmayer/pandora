using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.Repositories;

public sealed class ApiKeyRepository(IDataContextAccessor accessor)
    : StandardRepository<ApiKey, Guid>(accessor), IApiKeyRepository
{
    public Task<ApiKey?> FindActiveByKeyHashAsync(string keyHash, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(k => k.KeyHash == keyHash && k.RevokedAt == null, ct);

    public Task<ApiKey?> FindActiveForUserAsync(Guid id, Guid userId, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(k => k.Id == id && k.UserId == userId && k.RevokedAt == null, ct);

    // ponytail: every key in one read, like the user list; page it when an install has thousands.
    public async Task<IReadOnlyList<ApiKey>> ListActiveAsync(CancellationToken ct = default)
        => await Queryable().Where(k => k.RevokedAt == null).OrderByDescending(k => k.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<ApiKey>> ListActiveByUserAsync(Guid userId, CancellationToken ct = default)
        => await Queryable()
            .Where(k => k.UserId == userId && k.RevokedAt == null)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(ct);
}
