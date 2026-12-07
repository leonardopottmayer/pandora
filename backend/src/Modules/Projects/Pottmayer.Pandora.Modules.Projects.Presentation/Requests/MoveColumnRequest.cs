namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="ParentId">The new parent; null moves the column to the top.</param>
/// <param name="Position">0-based among the new siblings.</param>
public sealed record MoveColumnRequest(Guid? ParentId, int Position);
