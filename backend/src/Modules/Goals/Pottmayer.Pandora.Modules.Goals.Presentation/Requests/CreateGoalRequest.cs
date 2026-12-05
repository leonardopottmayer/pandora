namespace Pottmayer.Pandora.Modules.Goals.Presentation.Requests;

public sealed record CreateGoalRequest(
    string Name, string Kind, string Shape, string Rule, string? Period, string? Unit, string? Color, string? Icon,
    short Weekdays, bool Pace, string Display, DateOnly? Deadline, decimal Target, decimal? TargetMax,
    string Source = "manual", Guid? SourceRef = null, string? Currency = null,
    IReadOnlyList<TimeOnly>? ReminderTimes = null, IReadOnlyList<decimal>? QuickValues = null);
