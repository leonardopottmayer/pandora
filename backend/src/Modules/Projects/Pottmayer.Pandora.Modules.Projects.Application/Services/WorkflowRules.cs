using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>The checks of a state change against the type's workflow: its transitions and their reasons.</summary>
public static class WorkflowRules
{
    /// <summary>
    /// Whether an item may move from <paramref name="fromStateId"/> (null on create) to <paramref name="to"/> with
    /// <paramref name="reason"/>: the transitions must allow the move and the reason must be one of the transition's.
    /// </summary>
    public static Error? CheckTransition(ItemType type, Guid? fromStateId, WorkflowState to, string? reason)
    {
        if (reason is { Length: 0 or > Transition.ReasonMaxLength }) return ItemErrors.InvalidReason;
        // Staying put always works and keeps the reason the item has.
        if (fromStateId == to.Id) return null;

        // On create any state is allowed; a reason must be one a transition into that state carries.
        if (fromStateId is null)
            return reason is null || type.Transitions.Any(t => t.ToStateId == to.Id && t.Reasons.Contains(reason))
                ? null
                : ItemErrors.InvalidReason;

        if (type.Transitions.Count == 0) return reason is null ? null : ItemErrors.InvalidReason;
        if (type.FindTransition(fromStateId.Value, to.Id) is not { } transition) return ItemErrors.TransitionNotAllowed;
        return reason is null || transition.Reasons.Contains(reason) ? null : ItemErrors.InvalidReason;
    }

    /// <summary>The reason an item keeps: the one given, or its current one while it stays in the same state.</summary>
    public static string? NextReason(Guid? fromStateId, WorkflowState to, string? reason, string? currentReason) =>
        reason ?? (fromStateId == to.Id ? currentReason : null);
}
