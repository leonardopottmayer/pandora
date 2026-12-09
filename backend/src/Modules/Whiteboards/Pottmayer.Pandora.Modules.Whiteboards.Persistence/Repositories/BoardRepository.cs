using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardRepository(IDataContextAccessor accessor) : StandardRepository<Board, Guid>(accessor), IBoardRepository
{
    public Task<Board?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(b => b.Id == id && b.UserId == userId, ct);

    public async Task<IReadOnlyList<Board>> ListForUserAsync(Guid userId, bool archived, CancellationToken ct = default) =>
        await Set.Where(b => b.UserId == userId && b.Kind == Board.KindBoard && (b.ArchivedAt != null) == archived)
                 .OrderByDescending(b => b.UpdatedAt ?? b.CreatedAt)
                 .ToListAsync(ct);

    public async Task<IReadOnlyList<Board>> ListTemplatesForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.Where(b => b.UserId == userId && b.Kind == Board.KindTemplate)
                 .OrderByDescending(b => b.UpdatedAt ?? b.CreatedAt)
                 .ToListAsync(ct);
}
