namespace Pottmayer.Pandora.Modules.Files.Domain.Entities;

/// <summary>A tag on a library file (fil011).</summary>
public sealed class LibraryFileTag
{
    public Guid FileId { get; private set; }
    public Guid TagId { get; private set; }

    private LibraryFileTag() { }

    public static LibraryFileTag Create(Guid fileId, Guid tagId) => new() { FileId = fileId, TagId = tagId };
}
