using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// An image uploaded to a board (wbd005). It belongs to the user, so any of their boards can show it;
/// <see cref="BoardId"/> only records where it came from. The file lives in the user's library (Files), which
/// also keeps its size and its thumbnail, the preview the canvas loads; image items keep this row's id.
/// </summary>
public sealed class BoardImage : AggregateRoot<Guid>
{
    /// <summary>The largest file taken.</summary>
    public const long MaxSizeBytes = 20 * 1024 * 1024;

    public Guid UserId { get; private set; }
    public Guid? BoardId { get; private set; }
    public Guid LibraryFileId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private BoardImage() { }

    public static BoardImage Create(Guid userId, Guid? boardId, Guid libraryFileId, TimeProvider timeProvider) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        BoardId = boardId,
        LibraryFileId = libraryFileId,
        CreatedAt = timeProvider.GetUtcNow(),
    };
}
