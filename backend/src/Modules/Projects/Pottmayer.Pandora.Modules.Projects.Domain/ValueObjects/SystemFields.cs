namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>The system fields an item type may hide from its form. Title, state and parent are always shown.</summary>
public static class SystemFields
{
    public static readonly IReadOnlyList<string> Hideable =
    [
        "description", "acceptanceCriteria", "priority", "assignee", "storyPoints", "originalWork", "remainingWork",
        "completedWork", "startDate", "dueDate", "targetDate", "tags",
    ];
}
