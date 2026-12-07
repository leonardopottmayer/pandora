namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="ParentId">The new parent; null moves the iteration to the top.</param>
/// <param name="Position">0-based among the new siblings.</param>
public sealed record MoveIterationRequest(Guid? ParentId, int Position);
