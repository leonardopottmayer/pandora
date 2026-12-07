namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Color">A hex color such as #3366FF.</param>
/// <param name="AllowedParentTypeIds">Other types of the project an item of this type may sit under; empty means at the top.</param>
/// <param name="DescriptionTemplate">A block document as JSON a new item's description starts with.</param>
/// <param name="HiddenSystemFields">System fields the form hides: description, acceptanceCriteria, priority, assignee, storyPoints, originalWork, remainingWork, completedWork, startDate, dueDate, targetDate, tags.</param>
public sealed record CreateTypeRequest(
    Guid BacklogLevelId, string Name, string? Icon, string Color, IReadOnlyList<Guid>? AllowedParentTypeIds,
    string? DescriptionTemplate, IReadOnlyList<string>? HiddenSystemFields);
