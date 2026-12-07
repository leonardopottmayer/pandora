using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class AreaRepository(IDataContextAccessor accessor) : StandardRepository<Area, Guid>(accessor), IAreaRepository
{
    public async Task<IReadOnlyList<Area>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Set.Where(a => a.ProjectId == projectId).OrderBy(a => a.Position).ToListAsync(ct);
}
