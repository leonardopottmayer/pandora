using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the process editor: backlog levels, item types, workflow states and transitions.</summary>
public static class ProcessErrors
{
    public static Error LevelNotFound =>
        Error.NotFound("Process.LevelNotFound", "The backlog level was not found.");

    public static Error TypeNotFound =>
        Error.NotFound("Process.TypeNotFound", "The item type was not found.");

    public static Error StateNotFound =>
        Error.NotFound("Process.StateNotFound", "The workflow state was not found.");

    public static Error InvalidName =>
        Error.Validation("Process.InvalidName", "The name must have 1 to 60 characters.");

    public static Error InvalidColor =>
        Error.Validation("Process.InvalidColor", "The color must be a hex color such as #3366FF.");

    public static Error InvalidLevel =>
        Error.Validation("Process.InvalidLevel", "Only portfolio levels can be added or removed; a project keeps one requirement and one task level.");

    public static Error LevelInUse =>
        Error.Conflict("Process.LevelInUse", "Item types still belong to this level. Move or delete them first.");

    public static Error TypeInUse =>
        Error.Conflict("Process.TypeInUse", "Items of this type exist. Disable the type instead, or move its items to another type.");

    public static Error InvalidParents =>
        Error.Validation("Process.InvalidParents", "Allowed parents must be other types of the same project.");

    public static Error InvalidHiddenField =>
        Error.Validation("Process.InvalidHiddenField", "Only optional system fields can be hidden; title, state and parent are always shown.");

    public static Error CategoryRequired =>
        Error.Conflict("Process.CategoryRequired", "A workflow needs at least one state in each category from proposed to completed.");

    public static Error InvalidTargetState =>
        Error.Validation("Process.InvalidTargetState", "The items must move to another state of the same type.");

    public static Error InvalidTransition =>
        Error.Validation("Process.InvalidTransition", "A transition joins two different states of the type, once, and each reason has 1 to 60 characters.");

    public static Error InvalidCategory =>
        Error.Validation("Process.InvalidCategory", "The category must be proposed, in-progress, resolved, completed or removed.");
}
