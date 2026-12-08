using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IReleaseRepository : IStandardRepository<Release, Guid>
{
    /// <summary>The project's releases by target date (none last), then name, tracked.</summary>
    Task<IReadOnlyList<Release>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);
}
