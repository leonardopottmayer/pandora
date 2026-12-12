using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IBoardContentRepository : IStandardRepository<BoardContent, Guid>
{
    Task<BoardContent?> FindByBoardAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>
    /// Stores <paramref name="document"/> when the stored version is still <paramref name="expectedVersion"/>, and
    /// returns the new version; null when another save got there first. With <paramref name="keep"/>, the document it
    /// replaces is kept as a version in the same statement, unless it equals the new one.
    /// </summary>
    Task<int?> ReplaceAsync(
        Guid boardId, int expectedVersion, string document, DateTimeOffset at, VersionToKeep? keep = null,
        CancellationToken ct = default);
}

/// <summary>How the state a save replaces is recorded in the board's history.</summary>
public sealed record VersionToKeep(BoardVersionSource Source, long? RestoredFrom = null);
