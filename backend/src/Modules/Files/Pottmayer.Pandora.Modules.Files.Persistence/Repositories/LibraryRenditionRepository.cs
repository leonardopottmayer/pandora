using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Persistence.Repositories;

public sealed class LibraryRenditionRepository(IDataContextAccessor accessor)
    : StandardRepository<LibraryRendition, Guid>(accessor), ILibraryRenditionRepository
{
    public Task<LibraryRendition?> FindAsync(Guid fileId, string purpose, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(r => r.FileId == fileId && r.Purpose == purpose, ct);

    public async Task<IReadOnlyList<LibraryRendition>> GetByFileAsync(Guid fileId, CancellationToken ct = default) =>
        await Set.Where(r => r.FileId == fileId).ToListAsync(ct);

    public async Task<IReadOnlySet<Guid>> WithPurposeAsync(
        IReadOnlyCollection<Guid> fileIds, string purpose, CancellationToken ct = default)
    {
        if (fileIds.Count == 0) return new HashSet<Guid>();
        var ids = await Set.Where(r => fileIds.Contains(r.FileId) && r.Purpose == purpose).Select(r => r.FileId).ToListAsync(ct);
        return ids.ToHashSet();
    }
}
