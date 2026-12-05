namespace Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

/// <summary>The target of a goal from <see cref="StartsOn"/> on (goa002, GO-4).</summary>
public sealed class GoalTarget
{
    public Guid Id { get; private set; }
    public Guid GoalId { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public decimal Target { get; private set; }

    /// <summary>The top of the range of a <c>between</c> goal.</summary>
    public decimal? TargetMax { get; private set; }

    private GoalTarget() { }

    internal static GoalTarget Create(Guid goalId, DateOnly startsOn, decimal target, decimal? targetMax) =>
        new() { Id = Guid.CreateVersion7(), GoalId = goalId, StartsOn = startsOn, Target = target, TargetMax = targetMax };

    internal void Change(decimal target, decimal? targetMax)
    {
        Target = target;
        TargetMax = targetMax;
    }
}
