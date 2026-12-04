using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Goals.Application.Dtos;

/// <summary>A goal with its target periods, oldest first (GO-4).</summary>
public sealed record GoalDto(
    Guid Id, string Name, string Kind, string Shape, string Rule, string? Period, string? Unit, string? Color, string? Icon,
    short Weekdays, bool Pace, string Display, DateOnly StartsOn, DateOnly? Deadline, DateTimeOffset? ArchivedAt,
    IReadOnlyList<GoalTargetDto> Targets)
{
    public static GoalDto From(Goal g) => new(
        g.Id, g.Name, g.Kind.Value, g.Shape.Value, g.Rule.Value, g.Period?.Value, g.Unit, g.Color, g.Icon,
        g.Weekdays, g.Pace, g.Display.Value, g.StartsOn, g.Deadline, g.ArchivedAt,
        [.. g.Targets.OrderBy(t => t.StartsOn).Select(t => new GoalTargetDto(t.StartsOn, t.Target, t.TargetMax))]);
}
