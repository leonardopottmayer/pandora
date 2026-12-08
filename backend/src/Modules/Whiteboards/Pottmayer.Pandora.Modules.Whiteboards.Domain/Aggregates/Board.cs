using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// A whiteboard (wbd001): its name and state. What is drawn on it lives in <see cref="BoardContent"/> (wbd002), so
/// listing boards never loads their documents.
/// </summary>
public sealed class Board : AggregateRoot<Guid>
{
    public const int NameMaxLength = 100;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>How many items the document holds, kept on each save for the list.</summary>
    public int ItemCount { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Board() { }

    public static Result<Board> Create(Guid userId, string name, TimeProvider timeProvider)
    {
        var clean = CleanName(name);
        if (clean is null) return Result<Board>.Failure([BoardErrors.InvalidName]);
        return Result<Board>.Success(new Board
        {
            Id = Guid.CreateVersion7(), UserId = userId, Name = clean, CreatedAt = timeProvider.GetUtcNow(),
        });
    }

    public Error? Rename(string name, TimeProvider timeProvider)
    {
        var clean = CleanName(name);
        if (clean is null) return BoardErrors.InvalidName;
        Name = clean;
        UpdatedAt = timeProvider.GetUtcNow();
        return null;
    }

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

    private static string? CleanName(string? name)
    {
        var clean = name?.Trim();
        return string.IsNullOrEmpty(clean) || clean.Length > NameMaxLength ? null : clean;
    }
}
