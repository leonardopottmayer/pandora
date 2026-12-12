using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class BoardPictureRepository(IDataContextAccessor accessor)
    : StandardRepository<BoardPicture, Guid>(accessor), IBoardPictureRepository
{
    public async Task<HashSet<Guid>> WithPictureAsync(IReadOnlyCollection<Guid> boardIds, CancellationToken ct = default) =>
        [.. await Set.AsNoTracking().Where(p => boardIds.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct)];
}
