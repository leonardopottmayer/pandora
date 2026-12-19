using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;

public interface IProjectRepository : IStandardRepository<Project, Guid>
{
    Task<Project?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first (by start date, undated last).</summary>
    Task<IReadOnlyList<Project>> ListForUserAsync(Guid userId, CancellationToken ct = default);

    Task<bool> AnyForPositionAsync(Guid positionId, CancellationToken ct = default);
}
