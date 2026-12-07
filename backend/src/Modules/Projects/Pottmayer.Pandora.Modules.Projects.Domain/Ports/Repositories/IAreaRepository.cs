using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IAreaRepository : IStandardRepository<Area, Guid>
{
    /// <summary>The project's whole area tree, flat and tracked.</summary>
    Task<IReadOnlyList<Area>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);
}
