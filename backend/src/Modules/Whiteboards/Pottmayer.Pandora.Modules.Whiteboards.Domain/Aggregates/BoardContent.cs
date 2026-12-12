using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// The document of a board (wbd002); its id is the board's. <see cref="Version"/> counts saves: a save names the
/// version it started from and the repository refuses it when another save got there first.
/// </summary>
public sealed class BoardContent : AggregateRoot<Guid>
{
    /// <summary>The board document as JSON.</summary>
    public string Document { get; private set; } = string.Empty;

    public int Version { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private BoardContent() { }

    public static BoardContent Create(Guid boardId, string document, TimeProvider timeProvider) =>
        new() { Id = boardId, Document = document, Version = 1, UpdatedAt = timeProvider.GetUtcNow() };
}
