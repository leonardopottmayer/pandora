using Pottmayer.Pandora.Modules.Goals.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Goals.Domain.Ports.Repositories;

public interface IGoalEntryRepository : IStandardRepository<GoalEntry, Guid>
{
    /// <summary>The user's entries from <paramref name="from"/> to <paramref name="to"/>, inclusive, optionally of one goal.</summary>
    Task<IReadOnlyList<GoalEntry>> ListAsync(Guid userId, DateOnly from, DateOnly to, Guid? goalId, CancellationToken ct = default);

    Task<GoalEntry?> FindForUserAsync(Guid id, Guid goalId, Guid userId, CancellationToken ct = default);

    Task<bool> ExistsOnAsync(Guid goalId, DateOnly day, CancellationToken ct = default);
}
