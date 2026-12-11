namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Template">basic, agile or scrum.</param>
public sealed record CreateProjectRequest(string Key, string Name, string? Description, string Template);
