namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="State">planned, released or archived; null starts it planned, or keeps the current one on an update.</param>
/// <param name="Description">At most 2000 characters.</param>
public sealed record ReleaseRequest(string Name, DateOnly? TargetDate, string? State, string? Description);
