using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;

/// <summary>Errors of the boards. <see cref="InvalidDocument"/> and <see cref="InvalidItem"/> name the problem ({0}).</summary>
public static class BoardErrors
{
    public static Error NotFound =>
        Error.NotFound("Whiteboards.NotFound", "The board was not found.");

    public static Error InvalidName =>
        Error.Validation("Whiteboards.InvalidName", "The name must have 1 to 100 characters.");

    public static Error InvalidDocument(string problem) =>
        Error.Validation("Whiteboards.InvalidDocument", $"The board document is invalid: {problem}.",
            new Dictionary<string, object?> { ["problem"] = problem });

    public static Error InvalidItem(string problem) =>
        Error.Validation("Whiteboards.InvalidItem", $"The item is invalid: {problem}.",
            new Dictionary<string, object?> { ["problem"] = problem });

    public static Error ItemNotFound(string id) =>
        Error.NotFound("Whiteboards.ItemNotFound", $"The board has no item {id}.",
            new Dictionary<string, object?> { ["id"] = id });

    public static Error TemplateNotFound =>
        Error.NotFound("Whiteboards.TemplateNotFound", "The template was not found.");

    public static Error NoPicture =>
        Error.NotFound("Whiteboards.NoPicture", "The board has no picture yet: open it in the web app once, and it takes one.");

    public static Error InvalidPicture =>
        Error.Validation("Whiteboards.InvalidPicture", "The picture must be a PNG of at most 2048 pixels a side and 5 MB.");

    public static Error ImageNotFound =>
        Error.NotFound("Whiteboards.ImageNotFound", "The image was not found.");

    public static Error EmptyImage =>
        Error.Validation("Whiteboards.EmptyImage", "The file is empty.");

    public static Error ImageTooLarge =>
        Error.Validation("Whiteboards.ImageTooLarge", "The image is larger than 20 MB.");

    public static Error UnsupportedImage =>
        Error.Validation("Whiteboards.UnsupportedImage", "The file is not a PNG, JPEG, GIF or WebP image.");

    public static Error VersionConflict =>
        Error.Conflict("Whiteboards.VersionConflict", "The board changed somewhere else; reload it and try again.");

    public static Error VersionNotFound =>
        Error.NotFound("Whiteboards.VersionNotFound", "The board has no such version; it may have been pruned.");

    public static Error InvalidVersionName =>
        Error.Validation("Whiteboards.InvalidVersionName", "A version's name must have 1 to 80 characters.");
}
