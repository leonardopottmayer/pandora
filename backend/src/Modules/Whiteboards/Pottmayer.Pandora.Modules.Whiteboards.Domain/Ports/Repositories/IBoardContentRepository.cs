using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IBoardContentRepository : IStandardRepository<BoardContent, Guid>
{
    Task<BoardContent?> FindByBoardAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>
    /// Stores <paramref name="document"/> when the stored version is still <paramref name="expectedVersion"/>, and
    /// returns the new version; null when another save got there first.
    /// </summary>
    Task<int?> ReplaceAsync(Guid boardId, int expectedVersion, string document, DateTimeOffset at, CancellationToken ct = default);
}
