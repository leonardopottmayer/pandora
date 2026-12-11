using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Projects.Persistence.Repositories;

public sealed class BoardRepository(IDataContextAccessor accessor) : StandardRepository<Board, Guid>(accessor), IBoardRepository
{
    private IQueryable<Board> Full => Set.Include(b => b.Columns).ThenInclude(c => c.States).Include(b => b.Lanes);

    public async Task<IReadOnlyList<Board>> ListForProjectAsync(Guid projectId, CancellationToken ct = default) =>
        await Full.Where(b => b.ProjectId == projectId).AsSplitQuery().ToListAsync(ct);

    public Task<Board?> FindInProjectAsync(Guid projectId, Guid boardId, CancellationToken ct = default) =>
        Full.AsSplitQuery().FirstOrDefaultAsync(b => b.ProjectId == projectId && b.Id == boardId, ct);

    public async Task<IReadOnlyList<BoardItem>> ListItemsAsync(Guid boardId, CancellationToken ct = default) =>
        await DbContext.Set<BoardItem>().AsNoTracking().Where(i => i.BoardId == boardId).ToListAsync(ct);

    public async Task PlaceAsync(Guid boardId, Guid itemId, Guid columnId, Guid laneId, CancellationToken ct = default)
    {
        if (await DbContext.Set<BoardItem>().FindAsync([boardId, itemId], ct) is { } placed) placed.MoveTo(columnId, laneId);
        else await DbContext.Set<BoardItem>().AddAsync(BoardItem.Create(boardId, itemId, columnId, laneId), ct);
    }

    public async Task MoveLaneItemsAsync(Guid fromLaneId, Guid toLaneId, CancellationToken ct = default) =>
        await DbContext.Set<BoardItem>().Where(i => i.LaneId == fromLaneId).ExecuteUpdateAsync(s => s.SetProperty(i => i.LaneId, toLaneId), ct);

    public async Task<IReadOnlyList<WorkItem>> ListItemsOfTypesAsync(
        Guid projectId, IReadOnlyCollection<Guid> itemTypeIds, CancellationToken ct = default) =>
        await DbContext.Set<WorkItem>().AsNoTracking()
                       .Where(i => i.ProjectId == projectId && itemTypeIds.Contains(i.ItemTypeId))
                       .OrderBy(i => i.Rank).ThenBy(i => i.Number)
                       .ToListAsync(ct);

    public async Task<IReadOnlyList<(Guid ParentId, StateCategory Category)>> ChildStatesAsync(
        IReadOnlyCollection<Guid> parentIds, CancellationToken ct = default)
    {
        var rows = await (from i in DbContext.Set<WorkItem>()
                          join s in DbContext.Set<WorkflowState>() on i.StateId equals s.Id
                          where i.ParentId != null && parentIds.Contains(i.ParentId.Value)
                          select new { ParentId = i.ParentId!.Value, s.Category }).ToListAsync(ct);
        return [.. rows.Select(r => (r.ParentId, r.Category))];
    }
}
