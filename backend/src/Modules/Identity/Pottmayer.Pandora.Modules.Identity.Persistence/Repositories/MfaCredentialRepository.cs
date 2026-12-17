using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Persistence.Repositories;

public sealed class MfaCredentialRepository(IDataContextAccessor accessor)
    : StandardRepository<MfaCredential, Guid>(accessor), IMfaCredentialRepository
{
    public Task<MfaCredential?> FindByUserIdAsync(Guid userId, CancellationToken ct = default)
        => Queryable().AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId, ct);

    public async Task RemoveByUserIdAsync(Guid userId, CancellationToken ct = default)
    {
        var existing = await Queryable().Where(c => c.UserId == userId).ToListAsync(ct);
        if (existing.Count > 0)
            await RemoveRangeAsync(existing, ct);
    }

    public Task ConfirmAsync(Guid userId, DateTimeOffset confirmedAt, CancellationToken ct = default)
        => Queryable().Where(c => c.UserId == userId && c.ConfirmedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ConfirmedAt, confirmedAt), ct);

    public async Task<bool> TryRecordStepAsync(Guid userId, long step, CancellationToken ct = default)
        => await Queryable().Where(c => c.UserId == userId && (c.LastUsedStep == null || c.LastUsedStep < step))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.LastUsedStep, step), ct) == 1;
}
