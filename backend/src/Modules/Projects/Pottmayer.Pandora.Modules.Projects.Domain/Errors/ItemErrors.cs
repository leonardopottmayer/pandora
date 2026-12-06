using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

public static class ItemErrors
{
    public static Error NotFound =>
        Error.NotFound("Items.NotFound", "The work item was not found.");

    public static Error InvalidTitle =>
        Error.Validation("Items.InvalidTitle", "The title must have 1 to 255 characters.");

    public static Error InvalidType =>
        Error.Validation("Items.InvalidType", "The item type does not exist in this project or is disabled.");

    public static Error InvalidState =>
        Error.Validation("Items.InvalidState", "The state does not belong to the item's type.");

    public static Error InvalidParent =>
        Error.Validation("Items.InvalidParent", "The parent must be an item of the same project whose type may hold this one, and not one of its own children.");

    public static Error InvalidValue =>
        Error.Validation("Items.InvalidValue", "A priority goes from 1 to 4, estimates are zero or more, and a tag has at most 40 characters.");

    public static Error InvalidRichText =>
        Error.Validation("Items.InvalidRichText", "The text is not a valid block document.");

    public static Error Stale =>
        Error.Conflict("Items.Stale", "The item changed since it was loaded. Reload it and try again.");

    public static Error HasChildren =>
        Error.Conflict("Items.HasChildren", "The item has children. Move or delete them first.");

    public static Error CommentNotFound =>
        Error.NotFound("Items.CommentNotFound", "The comment was not found.");

    public static Error InvalidComment =>
        Error.Validation("Items.InvalidComment", "A comment cannot be empty.");

    public static Error NotCommentAuthor =>
        Error.Forbidden("Items.NotCommentAuthor", "Only the author can change a comment.");

    public static Error AttachmentNotFound =>
        Error.NotFound("Items.AttachmentNotFound", "The attachment was not found.");

    public static Error EmptyFile =>
        Error.Validation("Items.EmptyFile", "The file is empty.");

    public static Error FileTooLarge =>
        Error.Validation("Items.FileTooLarge", "The file is larger than 25 MB.");
}
