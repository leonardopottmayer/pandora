using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class IterationRepository(IDataContextAccessor accessor) : StandardRepository<Iteration, Guid>(accessor), IIterationRepository
{
    public async Task<IReadOnlyList<Iteration>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Set.Include(i => i.Capacity).Where(i => i.ProjectId == projectId).OrderBy(i => i.Position).AsSplitQuery().ToListAsync(ct);
}
