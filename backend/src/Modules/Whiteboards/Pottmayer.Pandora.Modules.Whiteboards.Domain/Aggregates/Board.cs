using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// A whiteboard (wbd001): its owner, name and state. What is drawn on it lives in <see cref="BoardContent"/> (wbd002),
/// so listing boards never loads their documents.
/// </summary>
public sealed class Board : AggregateRoot<Guid>
{
    public const int NameMaxLength = 100;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>The folder it sits in; null at the root.</summary>
    public Guid? FolderId { get; private set; }

    /// <summary>How many items the document holds, kept on each save for the list.</summary>
    public int ItemCount { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Board() { }

    /// <param name="folderId">A folder already checked to be the user's; null for the root.</param>
    public static Result<Board> Create(Guid userId, string name, int itemCount, TimeProvider timeProvider, Guid? folderId = null)
    {
        var clean = Names.Clean(name, NameMaxLength);
        if (clean is null) return Result<Board>.Failure([BoardErrors.InvalidName]);
        return Result<Board>.Success(new Board
        {
            Id = Guid.CreateVersion7(), UserId = userId, Name = clean, ItemCount = itemCount, FolderId = folderId,
            CreatedAt = timeProvider.GetUtcNow(),
        });
    }

    public Error? Rename(string name, TimeProvider timeProvider)
    {
        var clean = Names.Clean(name, NameMaxLength);
        if (clean is null) return BoardErrors.InvalidName;
        Name = clean;
        UpdatedAt = timeProvider.GetUtcNow();
        return null;
    }

    /// <summary>Into a folder already checked to be the user's, or the root (null). Not an edit: the edit time stays.</summary>
    public void MoveTo(Guid? folderId) => FolderId = folderId;

    public void SetArchived(bool archived, TimeProvider timeProvider)
    {
        ArchivedAt = archived ? ArchivedAt ?? timeProvider.GetUtcNow() : null;
        UpdatedAt = timeProvider.GetUtcNow();
    }

    /// <summary>The document was saved: the list shows the new count and the edit time.</summary>
    public void ContentSaved(int itemCount, TimeProvider timeProvider)
    {
        ItemCount = itemCount;
        UpdatedAt = timeProvider.GetUtcNow();
    }
}
