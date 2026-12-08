namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="MoveTo">Where the unfinished items go: another iteration not closed, or null for the backlog.</param>
public sealed record CloseSprintRequest(Guid? MoveTo);
