using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// The document of a board (wbd002) and its version; its id is the board's. A save names the version it started from; the repository
/// refuses it when another save got there first (optimistic concurrency).
/// </summary>
public sealed class BoardContent : AggregateRoot<Guid>
{
    /// <summary>The board document as JSON (<see cref="BoardDocument"/>).</summary>
    public string Document { get; private set; } = BoardDocument.Empty;

    public int Version { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private BoardContent() { }

    public static BoardContent Create(Guid boardId, TimeProvider timeProvider, string document = BoardDocument.Empty) =>
        new() { Id = boardId, Document = document, Version = 1, UpdatedAt = timeProvider.GetUtcNow() };
}
