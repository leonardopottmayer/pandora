using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;

/// <summary>How a list of library files is narrowed. Every set filter applies.</summary>
/// <param name="FolderId">Null with <paramref name="RootOnly"/> false: every folder.</param>
/// <param name="RootOnly">Only the files at the library's root (no folder).</param>
public sealed record LibraryFileQuery(
    Guid? FolderId = null,
    bool RootOnly = false,
    string? Search = null,
    string? Category = null,
    IReadOnlyCollection<Guid>? TagIds = null);

public interface ILibraryFileRepository : IStandardRepository<LibraryFile, Guid>
{
    Task<LibraryFile?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<LibraryFile>> GetManyForUserAsync(Guid userId, IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Newest first; <paramref name="take"/> null reads them all.</summary>
    Task<IReadOnlyList<LibraryFile>> ListAsync(Guid userId, LibraryFileQuery query, int skip, int? take, CancellationToken ct = default);

    Task<IReadOnlyList<LibraryFile>> GetInFolderAsync(Guid userId, Guid folderId, CancellationToken ct = default);

    /// <summary>How many files each folder holds directly, the root's under <see cref="Guid.Empty"/>.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByFolderAsync(Guid userId, CancellationToken ct = default);
}
