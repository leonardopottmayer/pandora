using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Goals.Persistence.Repositories;

public sealed class GoalEntryRepository(IDataContextAccessor accessor)
    : StandardRepository<GoalEntry, Guid>(accessor), IGoalEntryRepository
{
    public async Task<IReadOnlyList<GoalEntry>> ListAsync(Guid userId, DateOnly from, DateOnly to, Guid? goalId, CancellationToken ct = default) =>
        await Queryable().Where(e => e.UserId == userId && e.OccurredOn >= from && e.OccurredOn <= to && (goalId == null || e.GoalId == goalId))
                         .OrderBy(e => e.OccurredOn).ThenBy(e => e.OccurredAt).ThenBy(e => e.CreatedAt)
                         .ToListAsync(ct);

    public Task<GoalEntry?> FindForUserAsync(Guid id, Guid goalId, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(e => e.Id == id && e.GoalId == goalId && e.UserId == userId, ct);

    public Task<bool> ExistsOnAsync(Guid goalId, DateOnly day, CancellationToken ct = default) =>
        Queryable().AnyAsync(e => e.GoalId == goalId && e.OccurredOn == day, ct);
}
