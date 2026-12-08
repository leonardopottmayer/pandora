namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Reasons">The reasons an item may give when it moves this way; empty asks none.</param>
public sealed record TransitionRequest(Guid FromStateId, Guid ToStateId, IReadOnlyList<string>? Reasons);
