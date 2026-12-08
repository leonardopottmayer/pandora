namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Key">A new key, or null to keep it; the old key keeps working as an alias.</param>
public sealed record UpdateProjectRequest(string Name, string? Description, string? Key = null);
