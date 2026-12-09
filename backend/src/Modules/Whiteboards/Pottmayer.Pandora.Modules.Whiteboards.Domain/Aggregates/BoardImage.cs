using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

/// <summary>
/// An image uploaded to a board (wbd003, spec Q5). It belongs to the user, so any of their boards can show it (D2);
/// <see cref="BoardId"/> only records where it came from. The bytes live in the module's file storage: the original,
/// and a WebP preview when the original is bigger than <see cref="PreviewMaxSide"/>.
/// </summary>
public sealed class BoardImage : AggregateRoot<Guid>
{
    /// <summary>The longest side of the preview the canvas loads (D3).</summary>
    public const int PreviewMaxSide = 1024;

    /// <summary>The largest file taken.</summary>
    public const long MaxSizeBytes = 20 * 1024 * 1024;

    public Guid UserId { get; private set; }
    public Guid? BoardId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }

    /// <summary>Upright, after the EXIF orientation.</summary>
    public int Width { get; private set; }

    public int Height { get; private set; }
    public string StorageBackend { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string? PreviewStorageBackend { get; private set; }
    public string? PreviewStorageKey { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private BoardImage() { }

    public static BoardImage Create(
        Guid userId, Guid? boardId, string name, string contentType, long sizeBytes, int width, int height,
        string storageBackend, string storageKey, string? previewStorageKey, TimeProvider timeProvider) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        BoardId = boardId,
        Name = name,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        Width = width,
        Height = height,
        StorageBackend = storageBackend,
        StorageKey = storageKey,
        PreviewStorageBackend = previewStorageKey is null ? null : storageBackend,
        PreviewStorageKey = previewStorageKey,
        CreatedAt = timeProvider.GetUtcNow(),
    };
}
