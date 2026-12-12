using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

/// <summary>Keyed by (pack, user); the single-key lookups of the base contract are not used.</summary>
public interface IPackGrantRepository : IStandardRepository<PackGrant, Guid>
{
    Task<PackGrant?> FindAsync(Guid packId, Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<PackGrant>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
