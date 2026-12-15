using Pottmayer.Pandora.Modules.Files.Domain.ValueObjects;
using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Files.Domain.Entities;

/// <summary>
/// A file Pandora keeps (fil008). The bytes live in an <c>IFileStorage</c> backend; this row holds the
/// metadata and the (<see cref="StorageBackend"/>, <see cref="StorageKey"/>) pair that locates them.
/// <see cref="Name"/> is what the library shows and can be renamed; <see cref="OriginalFileName"/> is the
/// name it arrived with. <see cref="FolderId"/> null is the library's root.
/// </summary>
public sealed class LibraryFile : IAuditable
{
    public const int NameMaxLength = 255;
    public const int ExtensionMaxLength = 50;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? FolderId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string? Extension { get; private set; }
    public string ContentType { get; private set; } = string.Empty;
    public FileCategory Category { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public int? Width { get; private set; }
    public int? Height { get; private set; }
    public string StorageBackend { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private LibraryFile() { }

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= NameMaxLength;

    /// <summary>The lower-case extension of a file name, without the dot; null when it has none.</summary>
    public static string? ExtensionOf(string fileName)
    {
        var extension = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
        return extension.Length is 0 or > ExtensionMaxLength ? null : extension;
    }

    /// <summary>A name the library can keep: trimmed, at most <see cref="NameMaxLength"/>, "file" when empty.</summary>
    public static string NameFrom(string? fileName)
    {
        var name = Path.GetFileName(fileName?.Trim() ?? string.Empty);
        if (name.Length == 0) return "file";
        return name.Length <= NameMaxLength ? name : name[..NameMaxLength];
    }

    /// <summary>Records an upload whose bytes are already stored under <paramref name="storageKey"/>.</summary>
    public static LibraryFile Create(
        Guid userId, Guid? folderId, string fileName, string contentType, long sizeBytes, string fingerprint,
        int? width, int? height, string storageBackend, string storageKey)
    {
        var name = NameFrom(fileName);
        var extension = ExtensionOf(name);
        return new LibraryFile
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            FolderId = folderId,
            Name = name,
            OriginalFileName = name,
            Extension = extension,
            ContentType = contentType,
            Category = FileCategory.FromExtension(extension),
            SizeBytes = sizeBytes,
            Fingerprint = fingerprint,
            Width = width,
            Height = height,
            StorageBackend = storageBackend,
            StorageKey = storageKey
        };
    }

    public void Rename(string name) => Name = name.Trim();

    public void MoveTo(Guid? folderId) => FolderId = folderId;

    /// <summary>
    /// The name a download gets: <see cref="Name"/>, with the original extension added back when a rename
    /// dropped it, so the file still opens.
    /// </summary>
    public string DownloadName =>
        Extension is null || Name.EndsWith("." + Extension, StringComparison.OrdinalIgnoreCase) ? Name : $"{Name}.{Extension}";
}
