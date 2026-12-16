using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Persistence.Repositories;

public sealed class LibraryFileTagRepository(IDataContextAccessor accessor)
    : StandardRepository<LibraryFileTag, Guid>(accessor), ILibraryFileTagRepository
{
    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetByFilesAsync(
        IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default)
    {
        if (fileIds.Count == 0) return new Dictionary<Guid, IReadOnlyList<Guid>>();
        var rows = await Set.AsNoTracking().Where(t => fileIds.Contains(t.FileId)).ToListAsync(ct);
        return rows.GroupBy(t => t.FileId).ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)[.. g.Select(t => t.TagId)]);
    }

    public async Task SetAsync(Guid fileId, IReadOnlyCollection<Guid> tagIds, CancellationToken ct = default)
    {
        var current = await Set.Where(t => t.FileId == fileId).ToListAsync(ct);
        var stale = current.Where(t => !tagIds.Contains(t.TagId)).ToList();
        if (stale.Count > 0) await RemoveRangeAsync(stale, ct);
        foreach (var tagId in tagIds.Except(current.Select(t => t.TagId)))
            await AddAsync(LibraryFileTag.Create(fileId, tagId), ct);
    }
}
