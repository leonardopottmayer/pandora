using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Errors;

/// <summary>Errors of the iteration tree, the sprints and their capacity.</summary>
public static class IterationErrors
{
    public static Error NotFound =>
        Error.NotFound("Iterations.NotFound", "The iteration was not found.");

    public static Error InvalidName =>
        Error.Validation("Iterations.InvalidName", "The name must have 1 to 60 characters.");

    public static Error NameTaken =>
        Error.Conflict("Iterations.NameTaken", "Another iteration at the same place already has this name.");

    public static Error InvalidDates =>
        Error.Validation("Iterations.InvalidDates", "Give both dates or none, with the end on or after the start; a started sprint keeps its dates.");

    public static Error InvalidGoal =>
        Error.Validation("Iterations.InvalidGoal", "The goal has at most 500 characters.");

    public static Error InvalidParent =>
        Error.Validation("Iterations.InvalidParent", "The parent must be an iteration of the project, and not the iteration itself or one below it.");

    public static Error NotASprint =>
        Error.Validation("Iterations.NotASprint", "Only an iteration with a start and an end date is a sprint.");

    public static Error InvalidState =>
        Error.Conflict("Iterations.InvalidState", "Only a planned sprint starts, and a closed sprint cannot change state.");

    public static Error Closed =>
        Error.Validation("Iterations.Closed", "The iteration is closed: items cannot go into it.");

    public static Error InvalidMoveTarget =>
        Error.Validation("Iterations.InvalidMoveTarget", "Unfinished items go to another iteration of the project that is not closed, or to the backlog.");

    public static Error InvalidCapacity =>
        Error.Validation("Iterations.InvalidCapacity", "Hours per day go from 0 to 24, one row per member.");

    public static Error NotAMember =>
        Error.Validation("Iterations.NotAMember", "Capacity is set only for members of the project.");
}
