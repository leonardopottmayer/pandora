using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Files.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Persistence.Repositories;

public sealed class LibraryFileRepository(IDataContextAccessor accessor)
    : StandardRepository<LibraryFile, Guid>(accessor), ILibraryFileRepository
{
    public Task<LibraryFile?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId, ct);

    public async Task<IReadOnlyList<LibraryFile>> GetManyForUserAsync(
        Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        ids.Count == 0 ? [] : await Set.Where(f => f.UserId == userId && ids.Contains(f.Id)).ToListAsync(ct);

    public async Task<IReadOnlyList<LibraryFile>> ListAsync(
        Guid userId, LibraryFileQuery query, int skip, int? take, CancellationToken ct = default)
    {
        var files = Set.AsNoTracking().Where(f => f.UserId == userId);
        if (query.FolderId is { } folderId)
            files = files.Where(f => f.FolderId == folderId);
        else if (query.RootOnly)
            files = files.Where(f => f.FolderId == null);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            files = files.Where(f => EF.Functions.ILike(f.Name, pattern));
        }
        if (query.Category is { } category && FileCategory.IsSupported(category))
        {
            var value = FileCategory.FromValue(category);
            files = files.Where(f => f.Category == value);
        }
        if (query.TagIds is { Count: > 0 } tagIds)
        {
            // Every tag asked for: count the matching links per file.
            var tags = DbContext.Set<LibraryFileTag>();
            files = files.Where(f => tags.Count(t => t.FileId == f.Id && tagIds.Contains(t.TagId)) == tagIds.Count);
        }

        // The time-ordered v7 id is the upload order.
        var ordered = files.OrderByDescending(f => f.Id).Skip(skip);
        return await (take is { } n ? ordered.Take(n) : ordered).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LibraryFile>> GetInFolderAsync(Guid userId, Guid folderId, CancellationToken ct = default) =>
        await Set.Where(f => f.UserId == userId && f.FolderId == folderId).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountByFolderAsync(Guid userId, CancellationToken ct = default)
    {
        var rows = await Set.Where(f => f.UserId == userId)
                            .GroupBy(f => f.FolderId)
                            .Select(g => new { g.Key, Count = g.Count() })
                            .ToListAsync(ct);
        return rows.ToDictionary(r => r.Key ?? Guid.Empty, r => r.Count);
    }
}
