using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IBacklogLevelRepository : IStandardRepository<BacklogLevel, Guid>
{
    Task<IReadOnlyList<BacklogLevel>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);
}
