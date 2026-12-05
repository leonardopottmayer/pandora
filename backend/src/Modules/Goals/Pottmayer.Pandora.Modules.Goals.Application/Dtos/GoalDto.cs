using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Goals.Application.Dtos;

/// <summary>
/// A goal with its target periods, oldest first (GO-4). A goal with a source (G2) carries where its number comes
/// from and whether it can be read now (<c>ok</c>, <c>unavailable</c>, <c>missing</c>, GO-14).
/// </summary>
public sealed record GoalDto(
    Guid Id, string Name, string Kind, string Shape, string Rule, string? Period, string? Unit, string? Color, string? Icon,
    short Weekdays, bool Pace, string Display, DateOnly StartsOn, DateOnly? Deadline, DateTimeOffset? ArchivedAt,
    IReadOnlyList<GoalTargetDto> Targets, string Source, Guid? SourceRef, string? Currency, string SourceStatus,
    IReadOnlyList<string> ReminderTimes, IReadOnlyList<decimal> QuickValues)
{
    public static GoalDto From(Goal g, string sourceStatus = "ok", IReadOnlyList<GoalTargetDto>? targets = null) => new(
        g.Id, g.Name, g.Kind.Value, g.Shape.Value, g.Rule.Value, g.Period?.Value, g.Unit, g.Color, g.Icon,
        g.Weekdays, g.Pace, g.Display.Value, g.StartsOn, g.Deadline, g.ArchivedAt,
        targets ?? [.. g.Targets.OrderBy(t => t.StartsOn).Select(t => new GoalTargetDto(t.StartsOn, t.Target, t.TargetMax))],
        g.Source.Value, g.SourceRef, g.Currency, sourceStatus,
        [.. g.ReminderTimes.Select(t => t.ToString("HH:mm"))], g.QuickValues);
}
