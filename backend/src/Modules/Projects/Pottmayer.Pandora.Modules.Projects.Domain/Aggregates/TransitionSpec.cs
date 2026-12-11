namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>A transition as the process editor sends it: two states of the type and the reasons it may carry.</summary>
public sealed record TransitionSpec(Guid FromStateId, Guid ToStateId, IReadOnlyList<string> Reasons);
