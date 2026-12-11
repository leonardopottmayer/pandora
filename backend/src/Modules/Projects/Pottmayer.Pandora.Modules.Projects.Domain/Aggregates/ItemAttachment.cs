using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A file on an item (prj023). The bytes live in the module's <c>IFileStorage</c>; this row points at them.</summary>
public sealed class ItemAttachment : AggregateRoot<Guid>
{
    public const long MaxSizeBytes = 25 * 1024 * 1024; // 25 MB, as in Notes and Finances

    public Guid ItemId { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string StorageBackend { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public Guid UploadedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private ItemAttachment() { }

    public static ItemAttachment Create(
        Guid itemId, string fileName, string contentType, long sizeBytes, string storageBackend, string storageKey, Guid userId,
        TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), ItemId = itemId, FileName = fileName, ContentType = contentType, SizeBytes = sizeBytes,
            StorageBackend = storageBackend, StorageKey = storageKey, UploadedBy = userId, CreatedAt = timeProvider.GetUtcNow(),
        };
}
