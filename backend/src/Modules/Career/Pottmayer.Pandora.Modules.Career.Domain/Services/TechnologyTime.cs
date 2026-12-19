using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Domain.Services;

/// <summary>
/// How long the user worked with a technology (spec §5): the union of the periods of every position and project
/// linked to it, in months. It is computed, never stored, so editing a date changes it at once.
/// </summary>
public static class TechnologyTime
{
    private const double DaysPerMonth = 365.25 / 12;

    /// <summary>A position or project's period; an open end runs to today.</summary>
    public sealed record Period(DateOnly Start, DateOnly? End);

    /// <summary>A project's own dates, each missing one taken from its position; null when nothing gives a start.</summary>
    public static Period? Of(Project project, Position? position)
    {
        var start = project.StartDate ?? position?.StartDate;
        return start is null ? null : new Period(start.Value, project.EndDate ?? position?.EndDate);
    }

    public static Period Of(Position position) => new(position.StartDate, position.EndDate);

    /// <summary>Whole months in the union of <paramref name="periods"/>: overlaps count once, the future not at all.</summary>
    public static int Months(IEnumerable<Period> periods, DateOnly today)
    {
        var days = 0;
        DateOnly? currentStart = null, currentEnd = null;
        foreach (var (start, end) in periods
                     .Select(p => (p.Start, End: p.End is { } e && e < today ? e : today))
                     .Where(p => p.Start <= p.End)
                     .OrderBy(p => p.Start))
        {
            // A period starting the day after the current one ends joins it: no gap between them.
            if (currentEnd is { } ce && start.DayNumber <= ce.DayNumber + 1)
            {
                if (end > ce) currentEnd = end;
                continue;
            }
            if (currentStart is { } cs) days += currentEnd!.Value.DayNumber - cs.DayNumber + 1;
            (currentStart, currentEnd) = (start, end);
        }
        if (currentStart is { } last) days += currentEnd!.Value.DayNumber - last.DayNumber + 1;
        return (int)Math.Round(days / DaysPerMonth, MidpointRounding.AwayFromZero);
    }
}
