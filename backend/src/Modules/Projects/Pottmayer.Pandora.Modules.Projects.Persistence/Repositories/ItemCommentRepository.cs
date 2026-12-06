using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class ItemCommentRepository(IDataContextAccessor accessor)
    : StandardRepository<ItemComment, Guid>(accessor), IItemCommentRepository
{
    public async Task<IReadOnlyList<ItemComment>> ListForItemAsync(Guid itemId, CancellationToken ct = default) =>
        await Set.Where(c => c.ItemId == itemId).OrderBy(c => c.CreatedAt).ToListAsync(ct);

    public Task<ItemComment?> FindForItemAsync(Guid itemId, Guid id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(c => c.ItemId == itemId && c.Id == id, ct);
}
