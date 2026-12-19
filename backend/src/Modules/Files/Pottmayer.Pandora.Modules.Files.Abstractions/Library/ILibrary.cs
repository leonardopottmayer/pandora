namespace Pottmayer.Pandora.Modules.Files.Abstractions.Library;

/// <summary>
/// The library, as other modules see it: a module stores a file here and keeps only its id. Removing a
/// module's attachment only drops that id (the file stays in the library); deleting a file is the user's
/// act in the library, refused while any <see cref="ILibraryUsageSource"/> reports a usage.
/// </summary>
public interface ILibrary
{
    /// <summary>
    /// Stores a file sent from a module screen, in that module's folder (created on first use). Fails
    /// with <c>Files.LibraryFileEmpty</c>, <c>Files.LibraryFileTooLarge</c>.
    /// </summary>
    /// <param name="module">One of <see cref="LibraryModules"/>.</param>
    Task<LibraryAddResult> AddAsync(
        Guid userId, string module, string fileName, string contentType, byte[] content, CancellationToken ct = default);

    /// <summary>One of the user's files, or null when it does not exist or is not theirs.</summary>
    Task<LibraryFileInfo?> GetAsync(Guid userId, Guid fileId, CancellationToken ct = default);

    /// <summary>The user's files among <paramref name="fileIds"/>; ids that are not theirs are left out.</summary>
    Task<IReadOnlyList<LibraryFileInfo>> GetManyAsync(Guid userId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct = default);

    /// <summary>
    /// The bytes of one of the user's files, or of its thumbnail (the original when the image is already
    /// small). Null when the file is not theirs, or a thumbnail is asked of a file that is not an image.
    /// </summary>
    Task<LibraryContent?> OpenAsync(Guid userId, Guid fileId, bool thumbnail = false, CancellationToken ct = default);
}

/// <summary>A library file as a module sees it.</summary>
/// <param name="Category">The catalog's categories: video, audio, image, document, ebook, archive, code, other.</param>
public sealed record LibraryFileInfo(
    Guid Id,
    string Name,
    string ContentType,
    string Category,
    long SizeBytes,
    int? Width,
    int? Height,
    DateTimeOffset CreatedAt);

/// <summary>Bytes to serve: the name a download gets, the content type and the content.</summary>
public sealed record LibraryContent(string FileName, string ContentType, byte[] Content);

/// <summary>The stored file, or why it was refused (an error code from <c>FilesErrors</c>).</summary>
public sealed record LibraryAddResult(LibraryFileInfo? File, string? ErrorCode)
{
    public bool IsSuccess => File is not null;
}

/// <summary>The modules that store files in the library; each one's uploads land in its own folder.</summary>
public static class LibraryModules
{
    public const string Finances = "finances";
    public const string Notes = "notes";
    public const string Projects = "projects";
    public const string Whiteboards = "whiteboards";
    public const string Career = "career";

    public static readonly IReadOnlyList<string> All = [Finances, Notes, Projects, Whiteboards, Career];
}
