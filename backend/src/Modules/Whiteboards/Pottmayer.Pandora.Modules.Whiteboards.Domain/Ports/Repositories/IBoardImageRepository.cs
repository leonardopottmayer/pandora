using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IBoardImageRepository : IStandardRepository<BoardImage, Guid>
{
    /// <summary>The user's image; null when it is someone else's or does not exist.</summary>
    Task<BoardImage?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>
    /// The user's boards whose current document shows one of these library files (an image item holding an image
    /// row that points at it): what the library lists as "used in".
    /// </summary>
    Task<IReadOnlyList<(Guid FileId, Guid BoardId, string BoardName)>> UsagesOfLibraryFilesAsync(
        Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);

    /// <summary>The user's images among these ids; others are left out.</summary>
    Task<IReadOnlyList<BoardImage>> ListForUserAsync(IReadOnlyCollection<Guid> ids, Guid userId, CancellationToken ct = default);
}
