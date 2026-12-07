using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class WorkItemRepository(IDataContextAccessor accessor) : StandardRepository<WorkItem, Guid>(accessor), IWorkItemRepository
{
    public Task<WorkItem?> FindByNumberAsync(Guid projectId, int number, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(i => i.ProjectId == projectId && i.Number == number, ct);

    public Task<WorkItem?> FindInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(i => i.ProjectId == projectId && i.Id == id, ct);

    public async Task<IReadOnlyList<WorkItem>> ListAsync(Guid projectId, Guid? itemTypeId, Guid? parentId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
                 .Where(i => i.ProjectId == projectId
                             && (itemTypeId == null || i.ItemTypeId == itemTypeId)
                             && (parentId == null || i.ParentId == parentId))
                 .OrderBy(i => i.Number)
                 .ToListAsync(ct);

    public Task<bool> HasChildrenAsync(Guid itemId, CancellationToken ct = default) =>
        Set.AnyAsync(i => i.ParentId == itemId, ct);

    public async Task<IReadOnlyList<Guid>> AncestorIdsAsync(Guid itemId, CancellationToken ct = default) =>
        await DbContext.Database.SqlQuery<Guid>($"""
            WITH RECURSIVE up AS (
                SELECT parent_id, 1 AS depth FROM projects.prj012_item WHERE id = {itemId}
                UNION ALL
                SELECT i.parent_id, up.depth + 1 FROM projects.prj012_item i JOIN up ON i.id = up.parent_id
                WHERE up.depth < 100)
            SELECT parent_id AS "Value" FROM up WHERE parent_id IS NOT NULL ORDER BY depth
            """).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> NumbersAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var list = ids.Distinct().ToList();
        return await Set.Where(i => list.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Number, ct);
    }

    public async Task<IReadOnlyList<WorkItem>> ListInStateAsync(Guid stateId, CancellationToken ct = default) =>
        await Set.Where(i => i.StateId == stateId).OrderBy(i => i.Number).ToListAsync(ct);

    public Task<bool> AnyOfTypeAsync(Guid itemTypeId, CancellationToken ct = default) =>
        Set.AnyAsync(i => i.ItemTypeId == itemTypeId, ct);

    // The rank column is COLLATE "C", so these comparisons and orderings are ordinal, like Rank.Between.
    public Task<string?> LastRankAsync(Guid projectId, CancellationToken ct = default) =>
        Set.Where(i => i.ProjectId == projectId).OrderByDescending(i => i.Rank).Select(i => i.Rank).FirstOrDefaultAsync(ct);

    public Task<string?> NeighbourRankAsync(Guid projectId, string rank, bool above, Guid exceptItemId, CancellationToken ct = default)
    {
        var others = Set.Where(i => i.ProjectId == projectId && i.Id != exceptItemId);
        return above
            ? others.Where(i => string.Compare(i.Rank, rank) > 0).OrderBy(i => i.Rank).Select(i => i.Rank).FirstOrDefaultAsync(ct)
            : others.Where(i => string.Compare(i.Rank, rank) < 0).OrderByDescending(i => i.Rank).Select(i => i.Rank).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<WorkItem>> ListInIterationsAsync(IReadOnlyCollection<Guid> iterationIds, CancellationToken ct = default) =>
        await Set.Where(i => i.IterationId != null && iterationIds.Contains(i.IterationId.Value))
                 .OrderBy(i => i.Rank).ThenBy(i => i.Number)
                 .ToListAsync(ct);

    public async Task<IReadOnlyList<WorkItem>> ListInAreasAsync(IReadOnlyCollection<Guid> areaIds, CancellationToken ct = default) =>
        await Set.Where(i => i.AreaId != null && areaIds.Contains(i.AreaId.Value)).OrderBy(i => i.Number).ToListAsync(ct);

    public async Task<IReadOnlyList<WorkItem>> ListInReleaseAsync(Guid releaseId, CancellationToken ct = default) =>
        await Set.Where(i => i.ReleaseId == releaseId).OrderBy(i => i.Number).ToListAsync(ct);

    public async Task<IReadOnlyList<WorkItem>> ListByNumbersAsync(Guid projectId, IReadOnlyCollection<int> numbers, CancellationToken ct = default) =>
        await Set.Where(i => i.ProjectId == projectId && numbers.Contains(i.Number)).ToListAsync(ct);

    public async Task<IReadOnlyList<WorkItem>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(i => ids.Contains(i.Id)).ToListAsync(ct);

    public async Task<IReadOnlyList<ItemLink>> ListLinksAsync(Guid itemId, CancellationToken ct = default) =>
        await DbContext.Set<ItemLink>().Where(l => l.FromItemId == itemId || l.ToItemId == itemId).OrderBy(l => l.CreatedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<ItemLink>> ListProjectLinksAsync(Guid projectId, CancellationToken ct = default) =>
        await (from l in DbContext.Set<ItemLink>().AsNoTracking()
               join i in Set on l.FromItemId equals i.Id
               where i.ProjectId == projectId
               select l).ToListAsync(ct);

    public async Task AddLinkAsync(ItemLink link, CancellationToken ct = default) => await DbContext.Set<ItemLink>().AddAsync(link, ct);

    public void RemoveLink(ItemLink link) => DbContext.Set<ItemLink>().Remove(link);
}
