using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

/// <summary>Boards, always loaded with their columns, mappings and lanes, and the cards' places (prj020).</summary>
public interface IBoardRepository : IStandardRepository<Board, Guid>
{
    /// <summary>The project's boards, tracked.</summary>
    Task<IReadOnlyList<Board>> ListForProjectAsync(Guid projectId, CancellationToken ct = default);

    Task<Board?> FindInProjectAsync(Guid projectId, Guid boardId, CancellationToken ct = default);

    /// <summary>The stored places of the board's cards.</summary>
    Task<IReadOnlyList<BoardItem>> ListItemsAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>Stores where a card was put, replacing its old place on the board.</summary>
    Task PlaceAsync(Guid boardId, Guid itemId, Guid columnId, Guid laneId, CancellationToken ct = default);

    /// <summary>Moves the cards stored in one lane to another.</summary>
    Task MoveLaneItemsAsync(Guid fromLaneId, Guid toLaneId, CancellationToken ct = default);

    /// <summary>The project's items of <paramref name="itemTypeIds"/>, by number, untracked.</summary>
    Task<IReadOnlyList<WorkItem>> ListItemsOfTypesAsync(Guid projectId, IReadOnlyCollection<Guid> itemTypeIds, CancellationToken ct = default);

    /// <summary>The state category of every child of <paramref name="parentIds"/>, by parent.</summary>
    Task<IReadOnlyList<(Guid ParentId, StateCategory Category)>> ChildStatesAsync(IReadOnlyCollection<Guid> parentIds, CancellationToken ct = default);
}
