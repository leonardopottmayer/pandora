using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Xunit;

namespace Pottmayer.Pandora.Modules.Projects.Tests;

public sealed class IterationTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();

    // Monday 2026-12-07 to Friday 2026-12-18: two weeks, ten weekdays.
    private static readonly DateOnly Start = new(2026, 12, 7);
    private static readonly DateOnly End = new(2026, 12, 18);

    private static Iteration Sprint(DateOnly? start = null, DateOnly? end = null) =>
        Iteration.Create(ProjectId, null, "Sprint 1", start ?? Start, end ?? End, null, 0, TimeProvider.System).Value!;

    [Fact]
    public void Working_days_are_the_weekdays_minus_the_team_days_off()
    {
        var sprint = Sprint();
        Assert.Equal(10, sprint.WorkingDays().Count);

        // A weekday off counts; a Saturday off changes nothing.
        Assert.Null(sprint.Edit("Sprint 1", Start, End, null, [new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 12)]));
        Assert.Equal(9, sprint.WorkingDays().Count);

        // A sprint from Saturday to Sunday has no working day.
        Assert.Empty(Sprint(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 13)).WorkingDays());
    }

    [Fact]
    public void Capacity_hours_are_hours_per_day_times_the_members_working_days()
    {
        var sprint = Sprint();
        sprint.Edit("Sprint 1", Start, End, null, [new DateOnly(2026, 12, 9)]);
        var user = Guid.NewGuid();
        var other = Guid.NewGuid();

        // Own days off: one weekday inside, one equal to the team's day off (counted once), one outside the sprint.
        Assert.Null(sprint.SetCapacity([
            new CapacityEntry(user, 6, [new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 9), new DateOnly(2027, 1, 4)]),
            new CapacityEntry(other, 4.5m, []),
        ]));

        Assert.Equal(6 * 8, sprint.CapacityHours(sprint.Capacity.Single(c => c.UserId == user)));
        Assert.Equal(4.5m * 9, sprint.CapacityHours(sprint.Capacity.Single(c => c.UserId == other)));

        // Replacing the list keeps, changes and drops rows.
        Assert.Null(sprint.SetCapacity([new CapacityEntry(other, 8, [])]));
        Assert.Equal(8 * 9, sprint.CapacityHours(Assert.Single(sprint.Capacity)));
    }

    [Fact]
    public void Capacity_is_checked()
    {
        var sprint = Sprint();
        var user = Guid.NewGuid();
        Assert.Equal(IterationErrors.InvalidCapacity, sprint.SetCapacity([new CapacityEntry(user, 25, [])]));
        Assert.Equal(IterationErrors.InvalidCapacity, sprint.SetCapacity([new CapacityEntry(user, 4, []), new CapacityEntry(user, 2, [])]));
        Assert.Empty(sprint.Capacity);

        var folder = Iteration.Create(ProjectId, null, "2026", null, null, null, 0, TimeProvider.System).Value!;
        Assert.Equal(IterationErrors.NotASprint, folder.SetCapacity([new CapacityEntry(user, 4, [])]));
    }

    [Fact]
    public void Dates_and_states_follow_the_sprint_rules()
    {
        Assert.Equal(IterationErrors.InvalidDates, Iteration.Create(ProjectId, null, "S", Start, null, null, 0, TimeProvider.System).Errors[0]);
        Assert.Equal(IterationErrors.InvalidDates, Iteration.Create(ProjectId, null, "S", End, Start, null, 0, TimeProvider.System).Errors[0]);
        Assert.Equal(IterationErrors.InvalidName, Iteration.Create(ProjectId, null, " ", null, null, null, 0, TimeProvider.System).Errors[0]);

        var folder = Iteration.Create(ProjectId, null, "Q4", null, null, null, 0, TimeProvider.System).Value!;
        Assert.Equal(IterationErrors.NotASprint, folder.Start());

        var sprint = Sprint();
        Assert.Null(sprint.Start());
        Assert.Equal(IterationErrors.InvalidState, sprint.Start());
        // A started sprint keeps its dates.
        Assert.Equal(IterationErrors.InvalidDates, sprint.Edit("Sprint 1", null, null, null, []));
        Assert.Null(sprint.Close());
        Assert.True(sprint.IsClosed);
        Assert.Equal(IterationErrors.InvalidState, sprint.Close());
    }
}
