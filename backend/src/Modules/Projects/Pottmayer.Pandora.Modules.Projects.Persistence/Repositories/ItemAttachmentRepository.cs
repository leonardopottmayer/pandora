using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class ItemAttachmentRepository(IDataContextAccessor accessor)
    : StandardRepository<ItemAttachment, Guid>(accessor), IItemAttachmentRepository
{
    public async Task<IReadOnlyList<ItemAttachment>> ListForItemAsync(Guid itemId, CancellationToken ct = default) =>
        await Set.Where(a => a.ItemId == itemId).OrderBy(a => a.CreatedAt).ToListAsync(ct);

    public Task<ItemAttachment?> FindForItemAsync(Guid itemId, Guid id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(a => a.ItemId == itemId && a.Id == id, ct);

    public async Task<IReadOnlyList<string>> StorageKeysOfProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await DbContext.Set<WorkItem>()
                       .Where(i => i.ProjectId == projectId)
                       .Join(Set, i => i.Id, a => a.ItemId, (_, a) => a.StorageKey)
                       .ToListAsync(ct);
}
