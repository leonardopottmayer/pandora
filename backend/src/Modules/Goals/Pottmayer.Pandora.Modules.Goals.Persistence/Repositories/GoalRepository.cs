using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Goals.Persistence.Repositories;

public sealed class GoalRepository(IDataContextAccessor accessor) : StandardRepository<Goal, Guid>(accessor), IGoalRepository
{
    private IQueryable<Goal> WithTargets => Set.Include(g => g.Targets);

    public Task<Goal?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        WithTargets.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId, ct);

    public async Task<IReadOnlyList<Goal>> ListForUserAsync(Guid userId, bool archived, CancellationToken ct = default) =>
        await WithTargets.Where(g => g.UserId == userId && (g.ArchivedAt != null) == archived)
                         .OrderBy(g => g.CreatedAt)
                         .ToListAsync(ct);

    public async Task<IReadOnlyList<Goal>> ListWithRemindersAsync(CancellationToken ct = default) =>
        await WithTargets.Where(g => g.ArchivedAt == null && g.ReminderTimes.Length > 0).ToListAsync(ct);
}
