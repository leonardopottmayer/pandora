using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface ITechnologyLinkRepository : IStandardRepository<TechnologyLink, Guid>
{
    Task<IReadOnlyList<TechnologyLink>> ListForOwnersAsync(IReadOnlyCollection<Guid> ownerIds, CancellationToken ct = default);

    /// <summary>Every link of the user's technologies.</summary>
    Task<IReadOnlyList<TechnologyLink>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
