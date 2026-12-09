using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardImageRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardImage, Guid>(accessor), IBoardImageRepository
{
    public Task<BoardImage?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId, ct);

    public async Task<IReadOnlyList<BoardImage>> ListForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(i => ids.Contains(i.Id) && i.UserId == userId).ToListAsync(ct);
}
