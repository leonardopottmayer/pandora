using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// The last picture the web took of a board (wbd003), so agents can see it; its id is the board's. The bytes live in
/// the module's file storage. <see cref="DocumentVersion"/> is the save it shows; X, Y, W, H the board area it covers
/// (board units), so a frame can be cut out of it.
/// </summary>
public sealed class BoardPicture : AggregateRoot<Guid>
{
    /// <summary>The longest side of a picture the web uploads, in pixels.</summary>
    public const int MaxSide = 2048;

    /// <summary>The largest picture file taken.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    public string StorageBackend { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public int DocumentVersion { get; private set; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public double W { get; private set; }
    public double H { get; private set; }
    public DateTimeOffset TakenAt { get; private set; }

    private BoardPicture() { }

    public static Result<BoardPicture> Create(
        Guid boardId, string storageBackend, string storageKey, int documentVersion,
        double x, double y, double w, double h, TimeProvider timeProvider)
    {
        var picture = new BoardPicture { Id = boardId };
        if (picture.Replace(storageBackend, storageKey, documentVersion, x, y, w, h, timeProvider) is { } error)
            return Result<BoardPicture>.Failure([error]);
        return Result<BoardPicture>.Success(picture);
    }

    /// <summary>A newer picture takes this one's place; the caller deletes the old bytes.</summary>
    public Error? Replace(
        string storageBackend, string storageKey, int documentVersion,
        double x, double y, double w, double h, TimeProvider timeProvider)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(w) || !double.IsFinite(h) || w <= 0 || h <= 0)
            return BoardErrors.InvalidPicture;
        StorageBackend = storageBackend;
        StorageKey = storageKey;
        DocumentVersion = documentVersion;
        (X, Y, W, H) = (x, y, w, h);
        TakenAt = timeProvider.GetUtcNow();
        return null;
    }
}
