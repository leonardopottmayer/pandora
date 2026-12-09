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

    /// <summary>A board the user draws on.</summary>
    public const string KindBoard = "board";

    /// <summary>A template (spec Q6 D2): a board new ones are copied from, kept out of the board list.</summary>
    public const string KindTemplate = "template";

    /// <summary>The longest side of a picture the web uploads, in pixels.</summary>
    public const int PictureMaxSide = 2048;

    /// <summary>The largest picture file taken.</summary>
    public const long PictureMaxBytes = 5 * 1024 * 1024;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>How many items the document holds, kept on each save for the list.</summary>
    public int ItemCount { get; private set; }

    public string Kind { get; private set; } = KindBoard;

    /// <summary>The last picture the web took (D1): where its bytes are, the version it shows and the area it covers.</summary>
    public string? PictureStorageBackend { get; private set; }

    public string? PictureStorageKey { get; private set; }
    public int? PictureVersion { get; private set; }
    public DateTimeOffset? PictureTakenAt { get; private set; }
    public double? PictureX { get; private set; }
    public double? PictureY { get; private set; }
    public double? PictureW { get; private set; }
    public double? PictureH { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Board() { }

    public static Result<Board> Create(Guid userId, string name, TimeProvider timeProvider, string kind = KindBoard, int itemCount = 0)
    {
        var clean = CleanName(name);
        if (clean is null) return Result<Board>.Failure([BoardErrors.InvalidName]);
        return Result<Board>.Success(new Board
        {
            Id = Guid.CreateVersion7(), UserId = userId, Name = clean, Kind = kind, ItemCount = itemCount,
            CreatedAt = timeProvider.GetUtcNow(),
        });
    }

    public bool IsTemplate => Kind == KindTemplate;

    /// <summary>The web took a new picture of the board, showing <paramref name="version"/>.</summary>
    public void SetPicture(string backend, string key, int version, double x, double y, double w, double h, TimeProvider timeProvider)
    {
        PictureStorageBackend = backend;
        PictureStorageKey = key;
        PictureVersion = version;
        PictureX = x;
        PictureY = y;
        PictureW = w;
        PictureH = h;
        PictureTakenAt = timeProvider.GetUtcNow();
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
