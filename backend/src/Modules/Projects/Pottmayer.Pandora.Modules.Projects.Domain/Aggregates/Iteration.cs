using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A member's capacity as given in a request.</summary>
public sealed record CapacityEntry(Guid UserId, decimal HoursPerDay, IReadOnlyList<DateOnly> DaysOff);

/// <summary>
/// A node of a project's iteration tree (prj010) with the members' capacity (prj021). An iteration with both dates is
/// a sprint: planned, then active, then closed for good. The tree rules (sibling names, no move under itself) need the
/// other nodes, so the handlers check them.
/// </summary>
public sealed class Iteration : AggregateRoot<Guid>
{
    public const string Planned = "planned";
    public const string Active = "active";
    public const string Closed = "closed";
    public const int GoalMaxLength = 500;
    public const string PathSeparator = " › ";

    public Guid ProjectId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateOnly? StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string? Goal { get; private set; }
    public string State { get; private set; } = Planned;

    /// <summary>The team's days off.</summary>
    public DateOnly[] DaysOff { get; private set; } = [];

    public int Position { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private readonly List<IterationCapacity> _capacity = [];
    public IReadOnlyList<IterationCapacity> Capacity => _capacity;

    public bool IsSprint => StartDate is not null && EndDate is not null;

    public bool IsClosed => State == Closed;

    private Iteration() { }

    public static Result<Iteration> Create(
        Guid projectId, Guid? parentId, string name, DateOnly? startDate, DateOnly? endDate, string? goal, int position,
        TimeProvider timeProvider)
    {
        var iteration = new Iteration
        {
            Id = Guid.CreateVersion7(), ProjectId = projectId, ParentId = parentId, Position = position, CreatedAt = timeProvider.GetUtcNow(),
        };
        return iteration.Edit(name, startDate, endDate, goal, []) is { } error
            ? Result<Iteration>.Failure([error])
            : Result<Iteration>.Success(iteration);
    }

    /// <summary>The name as stored (trimmed), or null when it is not 1 to 60 characters.</summary>
    public static string? CleanName(string? name) => ItemType.CleanName(name);

    /// <summary>Sets the name, dates, goal and team days off; a started sprint keeps its dates.</summary>
    public Error? Edit(string name, DateOnly? startDate, DateOnly? endDate, string? goal, IReadOnlyList<DateOnly> daysOff)
    {
        if (CleanName(name) is not { } clean) return IterationErrors.InvalidName;
        if (startDate.HasValue != endDate.HasValue || startDate > endDate) return IterationErrors.InvalidDates;
        if (startDate is null && State != Planned) return IterationErrors.InvalidDates;
        var cleanGoal = string.IsNullOrWhiteSpace(goal) ? null : goal.Trim();
        if (cleanGoal is { Length: > GoalMaxLength }) return IterationErrors.InvalidGoal;

        (Name, StartDate, EndDate, Goal, DaysOff) = (clean, startDate, endDate, cleanGoal, [.. daysOff.Distinct().Order()]);
        return null;
    }

    public void MoveTo(Guid? parentId, int position) => (ParentId, Position) = (parentId, position);

    public Error? Start()
    {
        if (!IsSprint) return IterationErrors.NotASprint;
        if (State != Planned) return IterationErrors.InvalidState;
        State = Active;
        return null;
    }

    public Error? Close()
    {
        if (!IsSprint) return IterationErrors.NotASprint;
        if (State == Closed) return IterationErrors.InvalidState;
        State = Closed;
        return null;
    }

    /// <summary>Replaces the capacity list; the handler checks the users are members.</summary>
    public Error? SetCapacity(IReadOnlyList<CapacityEntry> entries)
    {
        if (!IsSprint) return IterationErrors.NotASprint;
        if (entries.Any(e => e.HoursPerDay is < 0 or > 24) || entries.Select(e => e.UserId).Distinct().Count() != entries.Count)
            return IterationErrors.InvalidCapacity;

        _capacity.RemoveAll(c => entries.All(e => e.UserId != c.UserId));
        foreach (var entry in entries)
        {
            DateOnly[] daysOff = [.. entry.DaysOff.Distinct().Order()];
            if (_capacity.FirstOrDefault(c => c.UserId == entry.UserId) is { } existing) existing.Set(entry.HoursPerDay, daysOff);
            else _capacity.Add(IterationCapacity.Create(Id, entry.UserId, entry.HoursPerDay, daysOff));
        }
        return null;
    }

    /// <summary>The weekdays (Monday to Friday) from start to end, both included, minus the team's days off.</summary>
    public IReadOnlyList<DateOnly> WorkingDays()
    {
        if (StartDate is not { } start || EndDate is not { } end) return [];
        var days = new List<DateOnly>();
        for (var day = start; day <= end; day = day.AddDays(1))
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !DaysOff.Contains(day)) days.Add(day);
        return days;
    }

    /// <summary>Hours per day times the working days the member is not off.</summary>
    public decimal CapacityHours(IterationCapacity capacity)
    {
        var days = WorkingDays();
        return capacity.HoursPerDay * days.Count(d => !capacity.DaysOff.Contains(d));
    }
}
