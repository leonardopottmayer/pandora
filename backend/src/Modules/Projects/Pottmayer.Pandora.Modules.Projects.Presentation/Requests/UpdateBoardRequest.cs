namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="CardFields">id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate or custom field ids.</param>
public sealed record UpdateBoardRequest(string Name, IReadOnlyList<string>? CardFields);
