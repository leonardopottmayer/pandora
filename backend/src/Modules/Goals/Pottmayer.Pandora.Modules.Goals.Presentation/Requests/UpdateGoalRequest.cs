namespace Pottmayer.Pandora.Modules.Goals.Presentation.Requests;

/// <param name="TargetFrom">The first day of the goal's current period; a changed target holds from it on.</param>
public sealed record UpdateGoalRequest(
    string Name, string? Unit, string? Color, string? Icon, short Weekdays, bool Pace, string Display, DateOnly? Deadline,
    decimal Target, decimal? TargetMax, DateOnly TargetFrom,
    IReadOnlyList<TimeOnly>? ReminderTimes = null, IReadOnlyList<decimal>? QuickValues = null);
