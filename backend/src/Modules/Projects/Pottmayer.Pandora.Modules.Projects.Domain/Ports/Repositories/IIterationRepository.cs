using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

/// <summary>Iterations, always loaded with their capacity (prj021).</summary>
public interface IIterationRepository : IStandardRepository<Iteration, Guid>
{
    /// <summary>The project's whole iteration tree, flat and tracked.</summary>
    Task<IReadOnlyList<Iteration>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);
}
