using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class BacklogLevelRepository(IDataContextAccessor accessor)
    : StandardRepository<BacklogLevel, Guid>(accessor), IBacklogLevelRepository
{
    public async Task<IReadOnlyList<BacklogLevel>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Set.Where(l => l.ProjectId == projectId).OrderBy(l => l.Position).ToListAsync(ct);
}
