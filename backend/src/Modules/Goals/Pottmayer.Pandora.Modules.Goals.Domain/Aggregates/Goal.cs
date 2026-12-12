using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Goals.Domain.Errors;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;
using Pottmayer.Tars.Core.Ddd;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

/// <summary>
/// Something the user measures (goa001): its kind, shape, rule and period are fixed at creation (GO-2); the
/// target is kept as validity periods in <see cref="Targets"/> (GO-4).
/// </summary>
public sealed partial class Goal : AggregateRoot<Guid>
{
    public const int NameMaxLength = 80;
    public const int UnitMaxLength = 20;
    public const int IconMaxLength = 30;
    public const short EveryDay = 127;
    public const int MaxReminderTimes = 24;
    public const int MaxQuickValues = 3;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public GoalKind Kind { get; private set; } = GoalKind.Quantity;
    public GoalShape Shape { get; private set; } = GoalShape.Recurring;
    public GoalRule Rule { get; private set; } = GoalRule.AtLeast;
    public GoalPeriod? Period { get; private set; }
    public string? Unit { get; private set; }
    public string? Color { get; private set; }
    public string? Icon { get; private set; }
    public short Weekdays { get; private set; } = EveryDay;
    public bool Pace { get; private set; }
    public GoalDisplay Display { get; private set; } = GoalDisplay.Bar;

    /// <summary>Where the number comes from (GO-10); a goal with a source takes no entries.</summary>
    public GoalSource Source { get; private set; } = GoalSource.Manual;

    /// <summary>The budget's category or the account the source follows.</summary>
    public Guid? SourceRef { get; private set; }

    /// <summary>The source's currency; null for a manual goal.</summary>
    public string? Currency { get; private set; }

    public bool HasSource => Source != GoalSource.Manual;

    /// <summary>The user's today when the goal was created; the first target starts on it.</summary>
    public DateOnly StartsOn { get; private set; }

    public DateOnly? Deadline { get; private set; }

    /// <summary>GO-15: when to remind, in the user's time zone, sorted.</summary>
    public TimeOnly[] ReminderTimes { get; private set; } = [];

    /// <summary>GO-18: the shortcuts of a quantity or duration goal.</summary>
    public decimal[] QuickValues { get; private set; } = [];

    /// <summary>GO-17: the time slot of the last reminder sent, so none goes out twice.</summary>
    public DateTimeOffset? LastRemindedAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private readonly List<GoalTarget> _targets = [];
    public IReadOnlyList<GoalTarget> Targets => _targets;

    private Goal() { }

    public static Result<Goal> Create(
        Guid userId, GoalKind kind, GoalShape shape, GoalRule rule, GoalPeriod? period, GoalSettings settings,
        decimal target, decimal? targetMax, DateOnly today, TimeProvider timeProvider, GoalSourceLink? source = null)
    {
        // GO-1: the two shapes do not mix; a scale (an average) has nothing to reach.
        var shapeOk = shape == GoalShape.Recurring
            ? period is not null && rule != GoalRule.Reach
            : period is null && rule == GoalRule.Reach && kind != GoalKind.Scale;
        if (!shapeOk) return Fail(GoalErrors.InvalidShape);

        var link = source ?? GoalSourceLink.Manual;
        if (!link.Fits(kind, shape, rule, period)) return Fail(GoalErrors.InvalidSource);

        var goal = new Goal
        {
            Id = Guid.CreateVersion7(), UserId = userId, Kind = kind, Shape = shape, Rule = rule, Period = period,
            StartsOn = today, CreatedAt = timeProvider.GetUtcNow(),
            Source = link.Source, SourceRef = link.Ref, Currency = link.Currency,
        };
        if (goal.Apply(settings) is { } settingsError) return Fail(settingsError);
        // GO-11: a budget goal's target is the budget's, read from Finances.
        if (goal.Source == GoalSource.Budget) return Result<Goal>.Success(goal);
        if (goal.ValidateTarget(target, targetMax) is { } targetError) return Fail(targetError);

        goal._targets.Add(GoalTarget.Create(goal.Id, today, target, targetMax));
        return Result<Goal>.Success(goal);
    }

    /// <summary>
    /// Changes what GO-2 allows. A new target starts on <paramref name="targetFrom"/> (the first day of the current
    /// period, GO-4), so the periods before it keep theirs; a goal with a deadline keeps a single target.
    /// </summary>
    public Error? Update(GoalSettings settings, decimal target, decimal? targetMax, DateOnly targetFrom, TimeProvider timeProvider)
    {
        if (Source == GoalSource.Budget)
        {
            if (Apply(settings) is { } budgetError) return budgetError;
            UpdatedAt = timeProvider.GetUtcNow();
            return null;
        }

        if (ValidateTarget(target, targetMax) is { } targetError) return targetError;
        if (Apply(settings) is { } settingsError) return settingsError;

        var from = Shape == GoalShape.Deadline || targetFrom < StartsOn ? StartsOn : targetFrom;
        _targets.RemoveAll(t => t.StartsOn > from);
        var inForce = _targets.Where(t => t.StartsOn <= from).MaxBy(t => t.StartsOn);
        if (inForce is null || inForce.StartsOn == from)
        {
            if (inForce is null) _targets.Add(GoalTarget.Create(Id, from, target, targetMax));
            else inForce.Change(target, targetMax);
        }
        else if (inForce.Target != target || inForce.TargetMax != targetMax)
        {
            _targets.Add(GoalTarget.Create(Id, from, target, targetMax));
        }

        UpdatedAt = timeProvider.GetUtcNow();
        return null;
    }

    /// <summary>GO-17: records the slot a reminder went out for.</summary>
    public void MarkReminded(DateTimeOffset slot) => LastRemindedAt = slot.ToUniversalTime();

    public void SetArchived(bool archived, TimeProvider timeProvider)
    {
        ArchivedAt = archived ? ArchivedAt ?? timeProvider.GetUtcNow() : null;
        UpdatedAt = timeProvider.GetUtcNow();
    }

    /// <summary>
    /// GO-3: the value an entry stores for this goal — a check is always 1, a scale an integer from 1 to 5, the rest
    /// anything above zero — or null when <paramref name="value"/> does not fit.
    /// </summary>
    public decimal? EntryValue(decimal? value)
    {
        if (Kind == GoalKind.Check) return 1;
        if (value is not > 0) return null;
        if (Kind == GoalKind.Scale && (value > 5 || value != decimal.Truncate(value.Value))) return null;
        return value;
    }

    /// <summary>Validates everything before changing anything, so a failed update leaves the goal as it was.</summary>
    private Error? Apply(GoalSettings s)
    {
        var name = s.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > NameMaxLength) return GoalErrors.InvalidName;

        // Only a sum or a measured value has a unit of the user's; minutes, days and grades have their own.
        // A goal with a source is in its currency.
        var unit = !HasSource && (Kind == GoalKind.Quantity || Kind == GoalKind.Measured) ? NullIfBlank(s.Unit) : null;
        var icon = NullIfBlank(s.Icon);
        var color = NullIfBlank(s.Color);
        if (unit?.Length > UnitMaxLength || icon?.Length > IconMaxLength || (color is not null && !ColorPattern().IsMatch(color))
            || s.Weekdays is < 1 or > EveryDay)
            return GoalErrors.InvalidAppearance;

        // GO-15, GO-18: whole minutes, no repeats; only a manual goal is reminded, only a sum of the user's has shortcuts.
        TimeOnly[] times = [.. (s.ReminderTimes ?? []).Select(t => new TimeOnly(t.Hour, t.Minute)).Distinct().Order()];
        if (times.Length > MaxReminderTimes || (HasSource && times.Length > 0)) return GoalErrors.InvalidReminders;
        decimal[] quick = [.. (s.QuickValues ?? []).Distinct()];
        if (quick.Length > 0 && (HasSource || (Kind != GoalKind.Quantity && Kind != GoalKind.Duration)
            || quick.Length > MaxQuickValues || quick.Any(v => v <= 0)))
            return GoalErrors.InvalidQuickValues;

        if (Shape == GoalShape.Deadline ? s.Deadline is not { } deadline || deadline <= StartsOn : s.Deadline is not null)
            return Shape == GoalShape.Deadline ? GoalErrors.InvalidDeadline : GoalErrors.InvalidShape;

        Name = name;
        Unit = unit;
        Icon = icon;
        Color = color;
        Weekdays = Period == GoalPeriod.Day && !HasSource ? s.Weekdays : EveryDay;
        Pace = s.Pace;
        Display = s.Display;
        Deadline = s.Deadline;
        ReminderTimes = times;
        QuickValues = quick;
        return null;
    }

    private Error? ValidateTarget(decimal target, decimal? targetMax)
    {
        if (target <= 0) return GoalErrors.InvalidTarget;
        if ((Rule == GoalRule.Between) != targetMax.HasValue) return GoalErrors.InvalidTarget;
        if (targetMax is { } max && max <= target) return GoalErrors.InvalidTarget;
        if (Kind == GoalKind.Scale && (targetMax ?? target) > 5) return GoalErrors.InvalidTarget;
        // One entry per day, so a daily check is done or not.
        if (Kind == GoalKind.Check && Period == GoalPeriod.Day && (target != 1 || targetMax is not null)) return GoalErrors.InvalidTarget;
        return null;
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Result<Goal> Fail(Error error) => Result<Goal>.Failure([error]);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorPattern();
}
