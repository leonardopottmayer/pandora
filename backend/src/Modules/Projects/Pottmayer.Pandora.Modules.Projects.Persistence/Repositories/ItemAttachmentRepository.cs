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

    public async Task<IReadOnlyList<(Guid FileId, string ProjectKey, int ItemNumber, string ItemTitle)>> UsagesOfLibraryFilesAsync(
        Guid uploaderId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default)
    {
        var rows = await Set.Where(a => a.UploadedBy == uploaderId && fileIds.Contains(a.LibraryFileId))
                            .Join(DbContext.Set<WorkItem>(), a => a.ItemId, i => i.Id, (a, i) => new { a.LibraryFileId, i.ProjectId, i.Number, i.Title })
                            .Join(DbContext.Set<Project>(), x => x.ProjectId, p => p.Id, (x, p) => new { x.LibraryFileId, p.Key, x.Number, x.Title })
                            .ToListAsync(ct);
        return [.. rows.Select(r => (r.LibraryFileId, r.Key, r.Number, r.Title))];
    }
}
