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

    /// <summary>
    /// Whether <paramref name="content"/> is a PNG the board takes: at most <see cref="MaxBytes"/>, and at most
    /// <see cref="MaxSide"/> pixels a side, read from its header (the 8-byte signature, then the IHDR chunk's width and
    /// height as big-endian integers).
    /// </summary>
    public static bool IsValidFile(byte[] content)
    {
        if (content.Length is < 24 || content.Length > MaxBytes) return false;
        if (!content.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return false;
        var width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(16, 4));
        var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(20, 4));
        return width is > 0 and <= MaxSide && height is > 0 and <= MaxSide;
    }

    /// <summary>
    /// The pixels of a <paramref name="width"/> × <paramref name="height"/> picture that show a board area (board units),
    /// cut to the picture's edges; <c>null</c> when the area is outside the picture.
    /// </summary>
    public (int X, int Y, int Width, int Height)? PixelsOf(double x, double y, double w, double h, int width, int height)
    {
        var left = Math.Clamp((int)Math.Floor((x - X) / W * width), 0, width);
        var top = Math.Clamp((int)Math.Floor((y - Y) / H * height), 0, height);
        var right = Math.Clamp((int)Math.Ceiling((x + w - X) / W * width), 0, width);
        var bottom = Math.Clamp((int)Math.Ceiling((y + h - Y) / H * height), 0, height);
        return right > left && bottom > top ? (left, top, right - left, bottom - top) : null;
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
