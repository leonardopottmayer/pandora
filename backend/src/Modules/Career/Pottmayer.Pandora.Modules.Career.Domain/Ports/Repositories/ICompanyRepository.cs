using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface ICompanyRepository : IStandardRepository<Company, Guid>
{
    Task<Company?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Ordered by name.</summary>
    Task<IReadOnlyList<Company>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
