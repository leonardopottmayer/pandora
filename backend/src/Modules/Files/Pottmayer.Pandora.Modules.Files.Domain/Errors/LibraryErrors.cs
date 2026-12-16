using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Files.Domain.Errors;

public static class LibraryErrors
{
    public static Error FileNotFound =>
        Error.NotFound("Files.LibraryFileNotFound", "That file was not found in the library.");

    public static Error FolderNotFound =>
        Error.NotFound("Files.LibraryFolderNotFound", "That folder was not found in the library.");

    public static Error TagNotFound =>
        Error.NotFound("Files.TagNotFound", "That tag was not found.");

    public static Error Empty =>
        Error.Validation("Files.LibraryFileEmpty", "The file is empty.");

    /// <summary>The database blob store's ceiling; a bucket backend is what would lift it.</summary>
    public static Error TooLarge =>
        Error.Validation("Files.LibraryFileTooLarge", "The file is larger than 25 MB.");

    public static Error InvalidName =>
        Error.Validation("Files.LibraryInvalidName", "A name is required, of up to 255 characters (100 for a folder).");

    public static Error InvalidTag =>
        Error.Validation("Files.InvalidTag", "A tag needs a name of up to 50 characters.");

    public static Error TagExists =>
        Error.Conflict("Files.TagExists", "There already is a tag with that name.");

    public static Error FolderCycle =>
        Error.Conflict("Files.LibraryFolderCycle", "A folder cannot be moved into itself or one of its subfolders.");

    /// <summary>Unknown, already used or expired: the agent asks for a new link.</summary>
    public static Error UploadLinkInvalid =>
        Error.NotFound("Files.UploadLinkInvalid", "This upload link is unknown, already used or expired; ask for a new one.");

    /// <summary>The usages are on the file (<c>GET /files/library/{id}</c>).</summary>
    public static Error InUse =>
        Error.Conflict("Files.LibraryFileInUse", "The file is in use; remove it from where it is used first.");
}
