using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;

public interface IMfaCredentialRepository : IStandardRepository<MfaCredential, Guid>
{
    Task<MfaCredential?> FindByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task RemoveByUserIdAsync(Guid userId, CancellationToken ct = default);
    /// <summary>Sets the confirmation time of the user's pending credential, straight in the database.</summary>
    Task ConfirmAsync(Guid userId, DateTimeOffset confirmedAt, CancellationToken ct = default);
    /// <summary>Records the step when it is later than the last one, atomically; false when it is not.</summary>
    Task<bool> TryRecordStepAsync(Guid userId, long step, CancellationToken ct = default);
}
