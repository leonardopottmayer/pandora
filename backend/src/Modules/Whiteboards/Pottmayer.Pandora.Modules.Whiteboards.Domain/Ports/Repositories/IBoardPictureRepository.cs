using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

/// <summary>Keyed by the board's id: <c>GetByIdAsync(boardId)</c> reads a board's picture.</summary>
public interface IBoardPictureRepository : IStandardRepository<BoardPicture, Guid>
{
    /// <summary>Which of <paramref name="boardIds"/> have a picture.</summary>
    Task<HashSet<Guid>> WithPictureAsync(IReadOnlyCollection<Guid> boardIds, CancellationToken ct = default);
}
