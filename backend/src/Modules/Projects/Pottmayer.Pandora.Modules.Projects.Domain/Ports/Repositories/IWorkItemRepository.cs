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

    /// <summary>The items in one workflow state, tracked so they can be moved.</summary>
    Task<IReadOnlyList<WorkItem>> ListInStateAsync(Guid stateId, CancellationToken ct = default);

    Task<bool> AnyOfTypeAsync(Guid itemTypeId, CancellationToken ct = default);

    /// <summary>The highest rank in the project, or null when it has no items.</summary>
    Task<string?> LastRankAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>
    /// The rank right above <paramref name="rank"/> in the project (or right below, when <paramref name="above"/> is
    /// false), leaving <paramref name="exceptItemId"/> out; null when there is none.
    /// </summary>
    Task<string?> NeighbourRankAsync(Guid projectId, string rank, bool above, Guid exceptItemId, CancellationToken ct = default);

    /// <summary>The items planned in any of <paramref name="iterationIds"/>, by rank, tracked.</summary>
    Task<IReadOnlyList<WorkItem>> ListInIterationsAsync(IReadOnlyCollection<Guid> iterationIds, CancellationToken ct = default);

    /// <summary>The items in any of <paramref name="areaIds"/>, tracked.</summary>
    Task<IReadOnlyList<WorkItem>> ListInAreasAsync(IReadOnlyCollection<Guid> areaIds, CancellationToken ct = default);

    /// <summary>The items of a release, tracked.</summary>
    Task<IReadOnlyList<WorkItem>> ListInReleaseAsync(Guid releaseId, CancellationToken ct = default);

    /// <summary>The project's items with these numbers, tracked; numbers with no item are left out.</summary>
    Task<IReadOnlyList<WorkItem>> ListByNumbersAsync(Guid projectId, IReadOnlyCollection<int> numbers, CancellationToken ct = default);

    /// <summary>The items with these ids, read only.</summary>
    Task<IReadOnlyList<WorkItem>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Every link from or to the item (prj013), tracked.</summary>
    Task<IReadOnlyList<ItemLink>> ListLinksAsync(Guid itemId, CancellationToken ct = default);

    /// <summary>Every link between the project's items, read only (queries over <c>linked:*</c>).</summary>
    Task<IReadOnlyList<ItemLink>> ListProjectLinksAsync(Guid projectId, CancellationToken ct = default);

    Task AddLinkAsync(ItemLink link, CancellationToken ct = default);

    void RemoveLink(ItemLink link);
}
