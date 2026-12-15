using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.Repositories;

public sealed class PasskeyRepository(IDataContextAccessor accessor)
    : StandardRepository<Passkey, Guid>(accessor), IPasskeyRepository
{
    public Task<Passkey?> FindByCredentialIdAsync(byte[] credentialId, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(p => p.CredentialId == credentialId, ct);

    public async Task<IReadOnlyList<Passkey>> ListByUserAsync(Guid userId, CancellationToken ct = default)
        => await Queryable()
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync(ct);
}
