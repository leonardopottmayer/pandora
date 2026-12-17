using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;

public interface IMfaRecoveryCodeRepository : IStandardRepository<MfaRecoveryCode, Guid>
{
    Task<IReadOnlyList<MfaRecoveryCode>> ListByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<int> CountActiveByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task RemoveAllForUserAsync(Guid userId, CancellationToken ct = default);
    /// <summary>Marks an unused code with that hash as used, atomically; false when there is none.</summary>
    Task<bool> TryConsumeAsync(Guid userId, string codeHash, DateTimeOffset usedAt, CancellationToken ct = default);
}
