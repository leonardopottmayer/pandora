using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class ItemRevisionRepository(IDataContextAccessor accessor)
    : StandardRepository<ItemRevision, Guid>(accessor), IItemRevisionRepository
{
    public async Task<IReadOnlyList<ItemRevision>> ListForItemAsync(Guid itemId, CancellationToken ct = default) =>
        await Set.Where(r => r.ItemId == itemId).OrderByDescending(r => r.ChangedAt).ThenByDescending(r => r.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<ItemRevision>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await (from r in Set.AsNoTracking()
               join i in DbContext.Set<WorkItem>() on r.ItemId equals i.Id
               where i.ProjectId == projectId
               select r).ToListAsync(ct);
}
