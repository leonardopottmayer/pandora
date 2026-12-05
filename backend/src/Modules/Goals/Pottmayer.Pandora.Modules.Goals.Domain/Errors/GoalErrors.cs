using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Errors;

public static class GoalErrors
{
    public static Error NotFound =>
        Error.NotFound("Goals.NotFound", "The goal was not found.");

    public static Error InvalidName =>
        Error.Validation("Goals.InvalidName", "The name must have 1 to 80 characters.");

    public static Error InvalidOption =>
        Error.Validation("Goals.InvalidOption", "The kind, rule, period or display is not one of the supported values.");

    public static Error InvalidShape =>
        Error.Validation("Goals.InvalidShape", "A recurring goal needs a period and the rule at least, at most or between; a goal with a deadline needs a deadline and the rule reach.");

    public static Error InvalidDeadline =>
        Error.Validation("Goals.InvalidDeadline", "The deadline must come after the goal starts.");

    public static Error InvalidTarget =>
        Error.Validation("Goals.InvalidTarget", "The target is not valid for this goal.");

    public static Error InvalidAppearance =>
        Error.Validation("Goals.InvalidAppearance", "The unit, color, icon or weekdays are not valid.");

    public static Error EntryNotFound =>
        Error.NotFound("Goals.EntryNotFound", "The entry was not found.");

    public static Error InvalidEntryValue =>
        Error.Validation("Goals.InvalidEntryValue", "The value is not valid for this goal.");

    public static Error EntryInFuture =>
        Error.Validation("Goals.EntryInFuture", "An entry cannot be on a day after today.");

    public static Error InvalidRange =>
        Error.Validation("Goals.InvalidRange", "The date range is invalid or too long.");

    public static Error InvalidSource =>
        Error.Validation("Goals.InvalidSource", "The source does not exist, is not available, or does not fit this kind of goal.");

    public static Error SourceHasNoEntries =>
        Error.Validation("Goals.SourceHasNoEntries", "A goal whose number comes from Finances takes no entries.");

    public static Error InvalidReminders =>
        Error.Validation("Goals.InvalidReminders", "A manual goal takes up to 24 reminder times; a goal from Finances takes none.");

    public static Error InvalidQuickValues =>
        Error.Validation("Goals.InvalidQuickValues", "Only a manual quantity or duration goal takes shortcuts: up to 3 values above zero.");

    public static Error AlreadyChecked =>
        Error.Conflict("Goals.AlreadyChecked", "This day is already marked.");
}
