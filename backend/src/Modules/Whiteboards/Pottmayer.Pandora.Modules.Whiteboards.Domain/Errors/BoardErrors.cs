using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;

/// <summary>Errors of boards, their pictures, images, versions and user templates. <see cref="InvalidDocument"/> names the problem ({0}).</summary>
public static class BoardErrors
{
    public static Error NotFound =>
        Error.NotFound("Whiteboards.NotFound", "The board was not found.");

    public static Error FolderNotFound =>
        Error.NotFound("Whiteboards.FolderNotFound", "The folder was not found.");

    public static Error FolderCycle =>
        Error.Validation("Whiteboards.FolderCycle", "A folder cannot go inside itself or one of its own folders.");

    public static Error InvalidName =>
        Error.Validation("Whiteboards.InvalidName", "The name must have 1 to 100 characters.");

    public static Error InvalidDocument(string problem) =>
        Error.Validation("Whiteboards.InvalidDocument", $"The board document is invalid: {problem}.",
            new Dictionary<string, object?> { ["problem"] = problem });

    /// <summary>An agent's item edit that cannot apply; <paramref name="problem"/> says why.</summary>
    public static Error InvalidEdit(string problem) =>
        Error.Validation("Whiteboards.InvalidEdit", $"The edit cannot apply: {problem}.",
            new Dictionary<string, object?> { ["problem"] = problem });

    /// <summary>Mermaid code or a draw.io file that cannot become items; <paramref name="problem"/> says why.</summary>
    public static Error ImportFailed(string problem) =>
        Error.Validation("Whiteboards.ImportFailed", $"The diagram cannot be imported: {problem}.",
            new Dictionary<string, object?> { ["problem"] = problem });

    public static Error VersionConflict =>
        Error.Conflict("Whiteboards.VersionConflict", "The board changed somewhere else; reload it and try again.");

    public static Error NoPicture =>
        Error.NotFound("Whiteboards.NoPicture", "The board has no picture yet: open it in the web app once, and it takes one.");

    public static Error FrameNotFound =>
        Error.NotFound("Whiteboards.FrameNotFound", "The board has no frame with this id.");

    public static Error FrameNotInPicture =>
        Error.Validation("Whiteboards.FrameNotInPicture", "The frame is outside the board's last picture: open the board in the web app, and it takes a new one.");

    public static Error InvalidPicture =>
        Error.Validation("Whiteboards.InvalidPicture", "The picture must be a PNG of at most 2048 pixels a side and 5 MB, covering an area with a positive width and height.");

    public static Error EmptyImage =>
        Error.Validation("Whiteboards.EmptyImage", "The image file is empty.");

    public static Error ImageTooLarge =>
        Error.Validation("Whiteboards.ImageTooLarge", "The image must be at most 20 MB.");

    public static Error UnsupportedImage =>
        Error.Validation("Whiteboards.UnsupportedImage", "The file is not an image Pandora can read (PNG, JPEG, GIF or WebP).");

    public static Error PackNotFound =>
        Error.NotFound("Whiteboards.PackNotFound", "The pack was not found, or it is not available to this user.");

    public static Error ImageNotFound =>
        Error.NotFound("Whiteboards.ImageNotFound", "The image was not found.");

    public static Error VersionNotFound =>
        Error.NotFound("Whiteboards.VersionNotFound", "The board has no such version; it may have been pruned.");

    public static Error InvalidVersionName =>
        Error.Validation("Whiteboards.InvalidVersionName", "A version's name must have 1 to 80 characters.");

    public static Error TemplateNotFound =>
        Error.NotFound("Whiteboards.TemplateNotFound", "The template was not found.");
}
