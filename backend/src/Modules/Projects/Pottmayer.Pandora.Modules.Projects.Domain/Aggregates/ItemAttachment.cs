using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A file on an item (prj023). The file lives in the uploader's library (Files); this row keeps its id. Removing
/// the attachment, the item or the project leaves the file in the library.
/// </summary>
public sealed class ItemAttachment : AggregateRoot<Guid>
{
    public const long MaxSizeBytes = 25 * 1024 * 1024; // 25 MB, as in Notes and Finances

    public Guid ItemId { get; private set; }
    public Guid LibraryFileId { get; private set; }

    /// <summary>Whose library holds the file: members read it through the item, not through their own library.</summary>
    public Guid UploadedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private ItemAttachment() { }

    public static ItemAttachment Create(
        Guid itemId, Guid libraryFileId, Guid userId, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), ItemId = itemId, LibraryFileId = libraryFileId, UploadedBy = userId,
            CreatedAt = timeProvider.GetUtcNow(),
        };
}
