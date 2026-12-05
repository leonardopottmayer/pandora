using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Goals.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;

/// <summary>What a goal's source points to (GO-10): a budget's category, an account, or nothing, with a currency.</summary>
public sealed partial record GoalSourceLink(GoalSource Source, Guid? Ref, string? Currency)
{
    public static readonly GoalSourceLink Manual = new(GoalSource.Manual, null, null);

    /// <summary>
    /// Whether the link is complete and the goal has the one shape its source allows: a budget is a monthly
    /// at-most sum, contributions a sum (per period at least, or reached by a deadline), a balance a value reached by a deadline.
    /// </summary>
    public bool Fits(GoalKind kind, GoalShape shape, GoalRule rule, GoalPeriod? period)
    {
        if (Source == GoalSource.Manual) return Ref is null && Currency is null;
        if (Currency is null || !CurrencyPattern().IsMatch(Currency)) return false;
        if (Source == GoalSource.Budget)
            return Ref is not null && kind == GoalKind.Quantity && rule == GoalRule.AtMost && period == GoalPeriod.Month;
        if (Source == GoalSource.Contributions)
            return Ref is null && kind == GoalKind.Quantity && (rule == GoalRule.AtLeast || (shape == GoalShape.Deadline && rule == GoalRule.Reach));
        return Ref is not null && kind == GoalKind.Measured && shape == GoalShape.Deadline && rule == GoalRule.Reach;
    }

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex CurrencyPattern();
}
