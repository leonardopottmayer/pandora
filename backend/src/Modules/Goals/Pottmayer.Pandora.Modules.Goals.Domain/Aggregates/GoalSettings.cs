using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

/// <summary>What can change on a goal after it is created (GO-2), besides the target.</summary>
/// <param name="Weekdays">Bit 0 = Monday … bit 6 = Sunday; only a daily goal uses it.</param>
/// <param name="ReminderTimes">GO-15: when to remind, in the user's time zone.</param>
/// <param name="QuickValues">GO-18: the shortcuts of a quantity or duration goal.</param>
public sealed record GoalSettings(
    string Name, string? Unit, string? Color, string? Icon, short Weekdays, bool Pace, GoalDisplay Display, DateOnly? Deadline,
    IReadOnlyList<TimeOnly>? ReminderTimes = null, IReadOnlyList<decimal>? QuickValues = null);
