namespace Pottmayer.Pandora.Modules.Files.Domain.Entities;

/// <summary>A smaller version of a library file the library made (fil009): today only an image's thumbnail.</summary>
public sealed class LibraryRendition
{
    public const string Thumbnail = "thumbnail";

    /// <summary>The longer side of a thumbnail; an image already this small is its own thumbnail.</summary>
    public const int ThumbnailMaxSide = 400;

    public Guid Id { get; private set; }
    public Guid FileId { get; private set; }
    public string Purpose { get; private set; } = string.Empty;
    public int Width { get; private set; }
    public int Height { get; private set; }
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string StorageBackend { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private LibraryRendition() { }

    public static LibraryRendition Create(
        Guid fileId, string purpose, int width, int height, string contentType, long sizeBytes,
        string storageBackend, string storageKey, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            FileId = fileId,
            Purpose = purpose,
            Width = width,
            Height = height,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            StorageBackend = storageBackend,
            StorageKey = storageKey,
            CreatedAt = createdAt
        };
}
