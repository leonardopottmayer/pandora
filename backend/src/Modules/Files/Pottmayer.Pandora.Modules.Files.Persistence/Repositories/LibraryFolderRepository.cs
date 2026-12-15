using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Persistence.Repositories;

public sealed class LibraryFolderRepository(IDataContextAccessor accessor)
    : StandardRepository<LibraryFolder, Guid>(accessor), ILibraryFolderRepository
{
    public Task<LibraryFolder?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId, ct);

    public Task<LibraryFolder?> FindModuleFolderAsync(Guid userId, string module, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(f => f.UserId == userId && f.Module == module, ct);

    public async Task<IReadOnlyList<LibraryFolder>> GetForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.Where(f => f.UserId == userId).OrderBy(f => f.Name).ToListAsync(ct);
}
