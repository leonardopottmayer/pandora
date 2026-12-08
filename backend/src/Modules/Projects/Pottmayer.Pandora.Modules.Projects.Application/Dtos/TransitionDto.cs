using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="Reasons">The reasons an item may give when it moves this way; empty means none is asked.</param>
public sealed record TransitionDto(Guid FromStateId, Guid ToStateId, IReadOnlyList<string> Reasons)
{
    public static TransitionDto From(Transition t) => new(t.FromStateId, t.ToStateId, t.Reasons);
}
