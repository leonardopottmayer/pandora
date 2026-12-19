using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface ITechnologyRepository : IStandardRepository<Technology, Guid>
{
    Task<Technology?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>The user's technology with this name, ignoring case.</summary>
    Task<Technology?> FindByNameAsync(Guid userId, string name, CancellationToken ct = default);

    /// <summary>Ordered by name.</summary>
    Task<IReadOnlyList<Technology>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
