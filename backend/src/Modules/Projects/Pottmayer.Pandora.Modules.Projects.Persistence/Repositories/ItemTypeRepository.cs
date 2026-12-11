using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class ItemTypeRepository(IDataContextAccessor accessor) : StandardRepository<ItemType, Guid>(accessor), IItemTypeRepository
{
    public async Task<IReadOnlyList<ItemType>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Set.Include(t => t.States).Include(t => t.Transitions).Where(t => t.ProjectId == projectId).OrderBy(t => t.Position).ToListAsync(ct);
}
