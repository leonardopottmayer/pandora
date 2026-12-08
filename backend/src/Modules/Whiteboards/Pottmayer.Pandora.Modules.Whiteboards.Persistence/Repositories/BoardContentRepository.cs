using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardContentRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardContent, Guid>(accessor), IBoardContentRepository
{
    public Task<BoardContent?> FindByBoardAsync(Guid boardId, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(c => c.Id == boardId, ct);

    public async Task<int?> ReplaceAsync(
        Guid boardId, int expectedVersion, string document, DateTimeOffset at, CancellationToken ct = default)
    {
        // One conditional UPDATE: the version check and the write cannot be split by another save.
        var changed = await Set.Where(c => c.Id == boardId && c.Version == expectedVersion)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Document, document)
                .SetProperty(c => c.Version, c => c.Version + 1)
                .SetProperty(c => c.UpdatedAt, at), ct);
        return changed == 1 ? expectedVersion + 1 : null;
    }
}
