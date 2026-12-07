using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the boards: the board, its column tree, its lanes and moving a card.</summary>
public static class BoardErrors
{
    public static Error NotFound =>
        Error.NotFound("Boards.NotFound", "The board was not found.");

    public static Error ColumnNotFound =>
        Error.NotFound("Boards.ColumnNotFound", "The column was not found on this board.");

    public static Error LaneNotFound =>
        Error.NotFound("Boards.LaneNotFound", "The lane was not found on this board.");

    public static Error InvalidName =>
        Error.Validation("Boards.InvalidName", "The name must have 1 to 60 characters.");

    public static Error InvalidColor =>
        Error.Validation("Boards.InvalidColor", "The color must be a hex color such as #3366FF.");

    public static Error InvalidWipLimit =>
        Error.Validation("Boards.InvalidWipLimit", "A WIP limit is a whole number greater than zero.");

    public static Error InvalidDefinitionOfDone =>
        Error.Validation("Boards.InvalidDefinitionOfDone", "The definition of done has at most 1000 characters.");

    public static Error InvalidColumnParent =>
        Error.Validation("Boards.InvalidColumnParent", "A column cannot go under itself or one of its own columns.");

    public static Error LastColumn =>
        Error.Conflict("Boards.LastColumn", "A board keeps at least one column.");

    public static Error NotALeaf =>
        Error.Validation("Boards.NotALeaf", "Only a column without sub-columns maps states.");

    public static Error InvalidMapping =>
        Error.Validation("Boards.InvalidMapping", "Each mapping takes a state of an item type of the board's level, one per type.");

    public static Error ColumnNotMapped =>
        Error.Validation("Boards.ColumnNotMapped", "The column has no state for this item's type.");

    public static Error DefaultBoard =>
        Error.Conflict("Boards.DefaultBoard", "The default board of a level cannot be deleted.");

    public static Error DefaultLane =>
        Error.Conflict("Boards.DefaultLane", "The default lane cannot be deleted.");

    public static Error InvalidCardField =>
        Error.Validation("Boards.InvalidCardField", "A card field is id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate or a custom field of the project.");

    public static Error ItemNotOnBoard =>
        Error.Validation("Boards.ItemNotOnBoard", "The item is not on this board: its type belongs to another level, or it was removed.");

    public static Error SprintBoard =>
        Error.Conflict("Boards.SprintBoard", "The sprint board of a project cannot be deleted.");

    public static Error InvalidStyleRule =>
        Error.Validation("Boards.InvalidStyleRule", "A board has at most 20 style rules, each with a condition and a hex color such as #3366FF.");
}
