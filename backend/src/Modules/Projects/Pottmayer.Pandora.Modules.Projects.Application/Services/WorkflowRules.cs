using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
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
        // J2 contract stub: the workflow agent replaces this body.
        return null;
    }

    /// <summary>The reason an item keeps: the one given, or its current one while it stays in the same state.</summary>
    public static string? NextReason(Guid? fromStateId, WorkflowState to, string? reason, string? currentReason) =>
        reason ?? (fromStateId == to.Id ? currentReason : null);
}
