using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;

public interface IRadarRepository : IStandardRepository<UserRadar, Guid>
{
    Task<UserRadar?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>The user's radars not archived, in their order.</summary>
    Task<IReadOnlyList<UserRadar>> ListForUserAsync(Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<UserRadar>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}
