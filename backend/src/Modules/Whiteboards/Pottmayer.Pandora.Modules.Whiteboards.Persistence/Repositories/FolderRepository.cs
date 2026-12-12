using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class FolderRepository(IDataContextAccessor accessor) : StandardRepository<Folder, Guid>(accessor), IFolderRepository
{
    public async Task<IReadOnlyList<Folder>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.Where(f => f.UserId == userId).OrderBy(f => f.Name).ToListAsync(ct);
}
