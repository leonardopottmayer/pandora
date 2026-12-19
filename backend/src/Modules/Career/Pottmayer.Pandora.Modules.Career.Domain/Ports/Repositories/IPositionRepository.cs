using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IPositionRepository : IStandardRepository<Position, Guid>
{
    Task<Position?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first (by start date).</summary>
    Task<IReadOnlyList<Position>> ListForUserAsync(Guid userId, CancellationToken ct = default);

    Task<bool> AnyForCompanyAsync(Guid companyId, CancellationToken ct = default);
}
