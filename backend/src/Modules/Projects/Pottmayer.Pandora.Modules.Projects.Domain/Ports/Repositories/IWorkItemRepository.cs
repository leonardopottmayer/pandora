using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;

public interface IWorkItemRepository : IStandardRepository<WorkItem, Guid>
{
    Task<WorkItem?> FindByNumberAsync(Guid projectId, int number, CancellationToken ct = default);

    Task<WorkItem?> FindInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default);

    /// <summary>The project's items, oldest first, optionally only those of one type or under one parent.</summary>
    Task<IReadOnlyList<WorkItem>> ListAsync(Guid projectId, Guid? itemTypeId, Guid? parentId, CancellationToken ct = default);

    Task<bool> HasChildrenAsync(Guid itemId, CancellationToken ct = default);

    /// <summary>The ids above <paramref name="itemId"/>, its parent first, up to the top.</summary>
    Task<IReadOnlyList<Guid>> AncestorIdsAsync(Guid itemId, CancellationToken ct = default);

    Task<IReadOnlyDictionary<Guid, int>> NumbersAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
}
