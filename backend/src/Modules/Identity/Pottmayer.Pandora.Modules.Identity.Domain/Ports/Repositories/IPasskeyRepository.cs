using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;

public interface IPasskeyRepository : IStandardRepository<Passkey, Guid>
{
    Task<Passkey?> FindByCredentialIdAsync(byte[] credentialId, CancellationToken ct = default);

    /// <summary>The user's passkeys, oldest first.</summary>
    Task<IReadOnlyList<Passkey>> ListByUserAsync(Guid userId, CancellationToken ct = default);
}
